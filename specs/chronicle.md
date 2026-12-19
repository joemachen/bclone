# Spec: The chronicle — the game telling its story back

> **Status: ✅ ALL FIVE PIECES BUILT, MERGED INTO `main` AND PUSHED — the last, the village tree, merged at D1155 and pushed at
> D1156. ✅ The person's page's and the Chronicle window's look approved at Phase 6's close — Joe's *"all are approved"* (D1225).** *(Read "⏸️ … Joe's to call on his Phase 6 walk (D1214)" until D1225;
> "📏📝 MEASURED AND SPECCED" as this line's head, and piece 5 "NOT MERGED", until D1220, Phase 6's gate.)* **History:**
> 📏📝 MEASURED AND SPECCED (D1131) ON `slice/chronicle` (claimed D1130, cut from `main` at `19ee6676`) — ✅ HIS FIVE CALLS
> ALL AS RECOMMENDED (D1132, *"All as recommended"*); ✅ THE VILLAGE TREE'S FOUR CALLS (6–9) ALL AS RECOMMENDED AND ITS LOOK, MOCK A
> (D1137, §3.6); ✅ PIECE 1, THE SIM'S FACTS, BUILT (D1138, §7.1 — `SimWorld.Chronicle.cs`, `ChronicleTests`); ✅ PIECE 2, THE
> COUSIN BAR, BUILT (D1141, §6 — `AreKin`, `KinBarTests`) AND MERGED INTO `main` (D1143); ✅ PIECE 3, THE PERSON'S PAGE, BUILT ON
> `slice/chronicle-page` (D1146, §3.7 — `FamilyOf`, `PersonPageTests`, `PersonTree.cs`, `Main.PersonPage.cs`, `VillageMap.Stones.cs`) AND
> MERGED INTO `main` (D1147); ✅ PIECE 4, THE CHRONICLE WINDOW, BUILT ON `slice/chronicle-window` (D1150, §3.8 — `TheFamilies`,
> `ChronicleWindowTests`, `Main.Chronicle.cs`) AND MERGED INTO `main` (D1151) — ITS LOOK AND THE PAGE'S JOE'S TO REVISIT LATER; ✅ PIECE 5,
> THE VILLAGE TREE, BUILT ON `slice/chronicle-tree` (D1154, §3.9 — `TheVillageTree`, `VillageTreeTests`, `VillageTree.cs`, the Records
> window's fifth tab), NOT MERGED.** *(Read "piece 5 not started" until D1154.)* *(Read "⏸️ five calls Joe's" until
> D1132; "nothing built yet" until D1138; "pieces 2–5 not started" until D1141; "built on `slice/cousin-bar`" until D1143; "pieces 3–5 not
> started" until D1146; "built on `slice/chronicle-page`, not merged" until D1147; "pieces 4–5 not started" until D1150; "built on `slice/chronicle-window`, not merged" until D1151.)* Spec first (`METHODOLOGY.md §2`); the instrument is `tools/harness/ZzKin.cs` (§2.4).
>
> Neighbours: `town-hall.md §12` (W13's Records window — Founders, Collections, Knowledge, Charts; the records kept from the founding),
> `cemetery.md §5.3` (the stone, the cemetery's card), `library-borrowing.md §5.3a` (kin by letter; D865's gap),
> `house-tiers.md §4.4` (the *generation* count, the family tree the tiers are learned on), `names-and-birthdays.md` (names, the
> older partner's surname, birthdays), `morale.md` (leaving), `nomads.md` (bands, the re-founding), `DESIGN.md §4` *What maturity
> looks like* 2 (D963) and *Joe's ideas* 1 (the elder's voice) and 4 (Kith of Death).

## 0. Joe's words

- **D963** (2026-11-28, to the coordinator, *"Yes, record it"*): the chronicle is the largest gap in *the game tells the story back* —
  *"a browsable family tree, each villager's life in a few lines, the cemetery as a record (W4's graves), and an end-of-run history of
  the valley"*; recommended after W13, before Phase 7's variety.
- **D865** (2026-11-23, addition 1): *"spec states whether kin are recorded as relatives in the family tree and whether they can marry
  into the host household"* — answered then: no parent links exist, so no bar; logged as a known gap.
- **2026-12-10**, to the coordinator: *"start a session that writes the plan and brings me its choices before anything is built."*
- **2026-12-10**, to the coordinator, after hearing of §3.2's tree around one person: *"i want to add in a village family tree - to the
  town hall as a new tab"*. Then, in this session: calls 6–9 *"All as recommended"*; of three mocks, *"A, the house chart"*; *"but you're
  going to need to pretty it up with some photoshop art, i suspect"*; the art *"After the tab stands"*, then *"actually, do it now"* (§3.6).

**Not this** (both read in the log before writing): D395's parked *"chronicle jump"* (*"more complex than fun"*) was a jump through
time, not a record; *"the family tree"* of D716–D723 is house tiers' **generation gate** (the cottage at a 3rd generation and 20 people,
the manor at a 5th and 45), not a screen. Neither is changed here.

## 1. Goal, and the pillars it answers to

§0's one line is the brief: *"old Mabel trained her granddaughter as herbalist before the fever took her."* The village lives that
sentence today and then forgets it — **the sim cannot say *granddaughter***, and the line that said *"before the fever took her"* is
gone at the next load (§2.2). The chronicle keeps the people's story where the player can read it back: who they were, whose they were,
how they lived and died, and what the valley went through.

- **§1.4 people, not spreadsheets — the test every screen here must pass.** A page is about a person, in sentences, never a table of a
  thousand rows. Lists exist to get to a person.
- **§1.1 / §1.6 legible.** Every clause is a kept fact said plainly, the same in a hundred years (`cemetery.md §5.3`'s rule for the stone).
  ⛔ **Nothing is invented**: no adjectives the sim did not earn (*"beloved"*, *"tireless"*), no guessed kinship (§5.2 fills in only what
  is certain).
- **§1.5 generational time.** The family is the unit the game is about; a tree is the generational loop made visible.
- **§1.2 meditative.** Read, never clicked to make anything happen (W13's rule, `town-hall.md §12.2`). Nothing in it stops the clock.

## 2. Measured — what exists (2026-12-10, `main` at `19ee6676`)

### 2.1 What a villager keeps today

`Villager.cs`, saved per villager, **the dead and the gone included** — nothing ever takes a villager out of `world.Villagers`:

| Kept | Where | Notes |
|---|---|---|
| name, surname, id | `Name`, `Surname` | surname is the household's: **the younger partner's birth surname is overwritten at pairing** (D467) |
| birthday | `BirthTick` | negative for a founder |
| how they came | `Founder`, `ArrivedAtTick`, `CameByLetterOf` | founder / re-founder; grown nomad; kin by letter *of* a household |
| generation | `Generation` | 1 for anyone new to the valley; a child is one more than the elder parent (D718). **Saved, not hashed** |
| household, partner | `HouseholdId`, `PartnerId` | **one partner for life** — `PartnerId` is never cleared, so a widow never re-pairs (and so there are no half-siblings) |
| trades | `Skills` — ticks, work, `Mastered` per trade | the years in each trade; **no tick of mastery** (W13 keeps only each trade's *first* master) |
| winters | `WintersSurvived` | |
| death or leaving | `Alive`, `CauseOfDeath`, `DiedAtTick`, `LeftAtTick` | old age, starvation, cold, fever; leaving is a fate beside death |
| grave | `BuriedAtTick`, `GraveAt`, `GravePlace` | which cemetery and place |

**Not kept anywhere:** **parents** (and so children, siblings, grandchildren); the household they were born into (only pairing moves
anybody, `HouseholdSystem.MoveIn`, and it rewrites `HouseholdId`); when they paired; when they mastered a trade; **the sentence said at
their death** (§2.2).

⭐ **The parents are in hand at every birth and dropped.** `HouseholdSystem.TryBirth` already finds the couple —
`(Villager mother, Villager father) = FertileCoupleOf(...)` — to set the child's `Generation`, and throws them away. Keeping them is two
ints. (⚠️ The local names are the code's; **the sim has no gender**, D465 — the chronicle says *parents* and *partner*, never *mother*,
*wife*.)

### 2.2 Where the story is told today, and what survives a load

| Where | What it says | Survives a load? |
|---|---|---|
| **The village log** (`Narrate`) | births *"to the Cooper household"*, couples, epitaphs (*"froze to death at 34 … on the walk back from the north woods"*), burials, departures, kin and bands arriving | ⛔ **No.** An in-memory sink (`Main.cs`, 400 entries kept on screen); a load starts it empty. The full trail is in `logs/Kith-<timestamp>.log`, one file a sitting, for engineers |
| **Moments** (`RaiseMoment`) | the first death, techniques, gifts, the empty valley | only those still undismissed |
| **A villager's card** | trade · age · household; birthday; *"Third generation in the valley"*; *"kin of the Haywards"* | yes — **living only**: `ShowVillager` returns at `!Alive`; the dead have no card |
| **The cemetery's card** | the names, newest first; each name's stone in its tooltip — `TheStoneSays`: *"Otto Ashford · 64. Died in Winter, Year 67, of old age. Beside Mira."* | yes. ⚠️ **A stone's own card on a click is not built** (`cemetery.md §5.3`); the dead before the first cemetery (`BurialsFromTick`) have no stone at all. 🐞 `TheStoneSays` has no words for **fever** (W6's cause came after it): a fever death reads *"Died in …."* with no cause — a fault found here, to fix in slice 1 |
| **W13's Records** (the hall, Year 49–58) | **Founders** (the four: main trade, years here, death, grave); **Collections** (firsts, with who and the year); **Knowledge**; **Charts** (people, worked out from the villagers; food and the old, sampled) | yes — `records`, saved, never hashed |
| **The valley's hard years** | droughts, blights, fires: foretold and narrated | ⛔ **No.** Only the *next* dry or blight year is kept (`NextDryYear`, `NextBlightYear`) |

**So most of a chronicle can be worked out from what is already kept** — a person's arrival, trades, partner, winters, death and grave;
the valley's births, deaths by cause and year, bands, kin, departures, firsts and lost techniques. **What cannot is the family** —
parents and everything that hangs off them — **and four smaller things**: when a couple paired, when a trade was mastered, the death's
own sentence (where they fell, what they were doing), and the hard years.

### 2.3 Size — measured on his saves

`tools/harness` reading of copies of two of his labelled saves (his saves folder untouched):

| | Ashbourne *old-line* (Year 74) | Hollowmere *old-line* (Year 93) |
|---|---|---|
| ever lived / alive | 137 / 101 | 94 / 76 |
| deepest generation | 5 | 6 |
| save file (gzip) / its JSON | 66,810 B / 1.85 MB | 41,686 B / 1.60 MB |
| villagers' JSON | 2,280 B a person | 2,287 B a person |
| **+ parents on everybody** | +25 B a person, **+2.0 %** of the file | +24 B, **+2.2 %** |
| **+ parents, paired year, mastery year, and an epitaph on every dead** | ~95 B a person, **+6–7 %** (random ids and words: an upper bound) | |

**At 200 people:** Ashbourne stepped on 60 years unattended reached **363 ever lived at 122 alive** (the first of §2.4's runs); a 200-year run with 200
alive will hold **~1,000–1,200 people ever** — ~2.5 MB of villager JSON today, and the chronicle's facts **~100 KB on top** (the
epitaphs most of it). **Negligible.** The cost to watch is not the save but the reading: a page or a history worked out from 1,200
people when it opens is microseconds; **a children-of index is kept where births happen and rebuilt on load, never per tick or per frame**
(CLAUDE.md's rule).

### 2.4 Kin marriage — how often, measured (`tools/harness/ZzKin.cs`)

The sim keeps no parents, so the harness notes them **from outside**: every child born while it steps is given its household's couple
(the pair `FertileCoupleOf` returns), and every new couple is read against those notes — siblings (a parent shared), first cousins (a
grandparent shared), across a generation (one's parent is the other's grandparent), unrelated. Only couples whose four parents are known
count. Two arms: copies of his two saves stepped on unattended, and fresh valleys played as `ColdStartTests` does.

| | couples formed | both families known | **siblings** | **first cousins** | **across a generation** | unrelated |
|---|---|---|---|---|---|---|
| Ashbourne, Year 74 → 154 | 100 | 55 | **0** | **2** (Year 133, 154) | **1** (Year 135) | 52 |
| Hollowmere, Year 93 → 173 | 46 | 21 | **0** | **1** (Year 147) | 0 | 20 |
| 12 fresh valleys, 150 years each | 26 | 22 | 0 | 0 | 0 | 22 |

(Ashbourne ended with 424 ever lived, 9 generations deep, 78 alive; Hollowmere 207 ever, 76 alive. The fresh valleys,
unattended, stay at 0–9 people — ⚠️ a harness is not a player, D447 — and two died out.)

- ⭐⭐ **Siblings never pair, and cannot: D865's *"two siblings who have both left home can pair today"* is wrong.** Nobody leaves home
  but by pairing — `MoveIn` is the one writer of `HouseholdId` — and a partner is for life. So two *unpaired* siblings are always under
  their parents' roof together, and `FindPartner` already refuses the same household. **The same holds for kin by letter**: they live in
  the host household, so they cannot pair with its unpaired children, and a child who has moved out is paired for good. Zero in every run,
  as the structure says.
- **The gap that is real is cousins** — and an aunt or uncle with a niece or nephew of the same age (*"Bramshaw Baker (18) & Vorkin Baker
  (18)"*): **4 of the 76 couples whose families were known, about 5 %**, every one late in a long village. ⚠️ **A floor**: a cousin can only
  be seen once the grandparents were noted, which in these runs was only the last few decades of each.
- **Nobody was left stranded by them:** when each of the four formed, **1–4 other unrelated villagers were free to pair that day** — a bar
  would have matched them with someone else.

### 2.5 The fill-in for an older save — certain, or nothing

An older save has no parents. **Some can be filled in with certainty**, from facts the save already holds:
- **an unpaired villager born here still stands on their birth household's list** — only pairing moves anybody (`MoveIn`, the one writer of
  `HouseholdId`), and the dead are never taken off a household's list (`IsReadyForAChild`'s comment);
- a household is taken over by a new couple only when **nobody in it lives** (`FindAnEmptyHome`), so a living child's list has had no
  other couple join since their birth;
- so **their parents are the one couple on that list who were alive, of an age to have a child (18–40), and carried the child's surname, on
  the child's birth tick.** Exactly one fits, or nothing is filled in.

It does not reach anybody who has paired (their birth household is lost, and the younger partner's surname with it): **on an old save, the
young are filled in and their parents' generation is not.** Checked against the noted truth in §2.4's runs:

| | his save at the load: born here / unpaired / **filled in** | against the noted truth: right / **wrong** / not filled |
|---|---|---|
| Ashbourne *old-line*, Year 74 | 91 / 36 (28 alive) / **36** | 111 / **0** / 125 — of the unpaired, 111 / 0 / 1 |
| Hollowmere *old-line*, Year 93 | 73 / 33 (32 alive) / **33** | 53 / **0** / 50 — of the unpaired, 53 / 0 / 0 |
| 12 fresh valleys | — | 151 / **0** / 48 — of the unpaired, 151 / 0 / 0 |

**Never wrong; every unpaired person but one filled in.** The *not filled* are the paired, as designed. So on his Ashbourne the load would
name the parents of the **36** young people still at home (and of the children who died there), and leave the **55** grown and paired
*"born here, before the valley kept its families"* — with their children filled in under them where those children are still at home.

⭐ **What it means for the bar (§6):** a cousin bar needs grandparents, and an old save never gets back the paired generation — so on his
saves it is blind until the children of today's young are grown (~40 years of play); in a new game it sees from the first births.

## 3. The shape — four things, one window

D963's four pieces, each with what it needs. Recommended as **one Chronicle window** (§3.5), call 3 — and, at Joe's word after the five
calls, **the whole village as a fifth tab of the Records window** (§3.6, calls 6–9).

### 3.1 A life in a few lines — every villager, living or dead

The person's page opens with a few sentences, each one clause from a kept fact, in the order of a life:

> **Anna Cooper** · 58 · *second generation in the valley*
> Born in Spring, Year 12, to Otto and Mira Ashford. Paired with Hal Cooper in Year 31; four children, two living.
> Twenty-two years a farmer, a master by 34; nine years a baker. Worked out crop rotation in Year 40.
> Survived 48 winters. Died of old age in Winter, Year 70; lies beside Hal in the cemetery.

| Clause | From | New? |
|---|---|---|
| born, when, to whom; *came with the cart* / *walked in with a band in Year 9* / *came up the valley at a letter from the Haywards* | `BirthTick`, parents, `Founder`, `ArrivedAtTick`, `CameByLetterOf` | **parents** |
| paired with whom, when; children, living | `PartnerId`, the children-of index | **parents**; **the year** (call 5) |
| trades, longest first; a master, and by what age | `Skills` | **the mastery tick** (call 5) — without it, *"a master farmer"* with no age |
| a technique worked out first, a trade's first master | W13's records (`FirstKnown`, first masters) | — |
| left the valley, when, why | `LeftAtTick`; contentment's causes are not kept per person — *"left the valley in Year 52"* | — |
| died: when, how, where; lies where, beside whom | `CauseOfDeath`, `DiedAtTick`, the grave, `BesideWhom` | **the death's own sentence** (call 5) — otherwise *"froze to death in Winter, Year 12"* without *where* |

Living villagers get the page too (reached from their card); it reads to *today*. A page never says what the sim does not know: a
person born before the records (§5.2) reads *"Born in Year 12 — before the valley kept its families."*

### 3.2 The family tree — around one person, walked by clicking

**Not a whole-valley chart** — *that is §3.6's, which Joe asked for after; this stays the person's page's.* At 1,000 people a whole tree
drawn open is a spreadsheet; Joe's *"browsable"* is a tree **around the person you are looking at**, three generations — their parents and their partner's, the couple, their children — with the grandparents
named above, and **every name a click** that moves the tree to them:

```
        Otto Ashford ─┬─ Mira Ashford           Ben Cooper ─┬─ Ruth Cooper        ← each one's parents (faded if dead)
                      │                                     │
                 Anna Cooper (58) ════════════════ Hal Cooper (†63)              ← the person and partner
                      ├──────────────┬───────────────┬───────────────┐
                 Tom (†3)       Edda (34)       Will (31)        Rose (†22)       ← children; a count of grandchildren under each
```

Siblings are one line under the parents (*"Siblings: Edda, Will"* — the sim has no gender, so never *brother*, *sister*, *son*,
*daughter*; the drawing is the view's and the art lane's to settle). Under the tree, **the founders' lines**: *"Descended from Otto Ashford and
Mira Ashford, founders"* where it is so. The tree is drawn by the view from a handful of ids; the sim holds only the links.

### 3.3 The cemetery as a record

- **A stone's click opens the person's page** — `cemetery.md §5.3`'s unbuilt *"Click it: the stone's card"*, become the chronicle page;
  the cemetery card's names do the same (they show `TheStoneSays` in a tooltip today).
- **The dead with no stone** (died before the first cemetery, or before `BurialsFromTick` on an old save) are in the chronicle all the same,
  *"lies where they fell, before there was a cemetery"* — they are people, not graves.
- `TheStoneSays` gains fever (§2.2's fault).

### 3.4 The valley's history — the run told back

One page, **a year at a time, only the years something happened**, each line a sentence from kept facts:

> **Year 1** — Otto, Mira, Hal and Ruth came with the cart.
> **Year 9** — The Weavers walked in, a band of five.
> **Year 12** — Anna Ashford was born, the first of the second generation.
> **Year 14** — A hard winter: five froze, among them Ben Cooper. *(from what is kept: deaths by cause and year)*
> **Year 23** — A dry year. *(needs the hard years, call 5)*
> **Year 31** — Hattie Green became the first master forager. The village raised its first stone cottage. *(W13's records)*
> **Year 52** — The last of the founders, Mira Ashford, died at 76. The town hall was raised in their name.
> **Year 69** — Crop rotation was lost; it went with Silar Wright.

Worked out when it opens from the villagers, W13's records and the hard years — never kept as text, so it reads the same on every load.
**The end of the run:** the game has no end (§0.1: *you lose villagers, not runs*); **the history is readable any day**, and when the valley
empties the moment that says so (`MortalitySystem.Kill`, D313) offers it — *"Read the valley's history"* — as the closing page. A
re-founded valley's history runs on through the empty years (`EmptiedAtTick`, D567).

### 3.5 Where it lives — one Chronicle window

- **A *Chronicle* window in the windows column from Year 1** — ⛔ **not** behind the town hall: the hall comes at Year 49–58 (W13's
  measurement), and a chronicle that opens after the first two generations are dead has missed them. Two pages:
  - **People** — the families, by surname, the living first, each opening a person's page (§3.1 + §3.2); a name to find someone. Grouped by
    family because *"the Coopers"* is a story and a sorted list of 1,000 names is a spreadsheet.
  - **The valley** — §3.4.
- **Reached from** a villager's card (*"Their life"*), the cemetery's names and a stone, the Records window's Founders, and the empty-valley
  moment.
- ⚠️ **The Records window (W13) stays the hall's** — the hall's monument to the founders and its collections. Joe *"doesn't love"* its
  design (D1125, his to revisit): the chronicle does not redesign it, and it does not fold it in. If he wants one window later, that is his
  W13 revisit. **One amendment, his (D1137): it gains a fifth tab, *Family tree*** (§3.6) — the whole village, where the Chronicle's pages
  are one person at a time.

### 3.7 ✅ The person's page as built (D1146, piece 3)

- **The sim gives the family, the view draws it.** `SimWorld.FamilyOf(v)` returns a `FamilyOnThePage`: the partner, the person's parents
  and the partner's, the grandparents (the person's parents' parents), the children **eldest first by birth** with a count of each one's
  own children, the siblings eldest first (every child of either parent, so half-siblings too), and the founders behind them — walked up
  every kept parent, never the person themself. Only what is kept: a parent not recorded is absent, never guessed (§1.1). Read when the
  page opens and once a game day while it is open; nothing is kept or hashed for it.
- **The page** (`Main.PersonPage.cs`) is a floating window 784 wide: the title is `LifeHeading`, then the `LifeOf` sentences, then the
  tree *(since D1318 the family's shield by the title, and the family they were born to when it was another: `family-sigils.md §6`)*, then *"Siblings: …"* and *"Descended from … , founders"* (*"…, a founder"* for one) as names you click. A ‹ steps back through
  the people you walked; ✕ closes it. It grows with what it holds, up to 560 high, then scrolls; a tree wider than the page scrolls
  across inside it.
- **The tree** (`PersonTree.cs`) is drawn to `family-tree-art.md §3` with A448's painted pieces: ribbons in the surname's colour (faded for
  the dead, an age or *"† age"* under the name), a knot between each couple, boughs of bark with sprigs from a knot down to each child.
  The person's parents on the left, the partner's on the right, the couple below, their children below them, *"+N grandchildren"* under a
  child who has any; the grandparents' first names over each parent. A side whose parents were not kept says *"came from outside the
  valley"* (a founder, a walker-in, one who came at a letter) or *"parents not recorded"*; where neither side has parents the notes sit
  just above the couple. **Every name is a click** that moves the page to them; the person's own is outlined.
- **Reached from** a villager's card (*"Their life"*, under its footer), the cemetery card's names (each still showing `TheStoneSays` as its
  tooltip), and **a click on a grave on the map** — its stone or its mound, in the cemetery's own turned frame, as its yard is drawn
  (`VillageMap.Stones.cs`); the rest of the yard is still the cemetery's card. The Records window's Founders and the empty-valley moment
  link to it with piece 4.
- **Probed:** `person page:` (the fullest posed family laid — 14 ribbons, 3 knots, 20 boughs — fits a page 784 wide; a couple with neither
  side's parents kept stands under 120 high; *Their life* opens a villager's page) and `stones:` (a turned yard of twenty places: each laid
  stone, a point just beside it and its mound answer with their own place, a free place and the hedge with nothing). The click itself through the map, on a copy of Joe's Ashbourne, opened Irholt Day's page — seen, not probed.

### 3.8 ✅ The Chronicle window as built (D1150, piece 4)

- **On the windows column from Year 1**, between *Log* and *Valley*: the word *Chronicle* opens a floating window 640 wide with two
  tabs.
- **People** — `SimWorld.TheFamilies()`: everyone who has lived in the valley, grouped by surname; the families with anyone living
  first, then those with nobody left, each run by surname; inside a family the living, then the gone, each eldest first. A family is
  its name and *"4 living · 7 gone"*, then its first names as links — the living with their age, the dead faded with *"† 63"*, one who
  left *"…, left"*, each one's `LifeHeading` as its tooltip — and a name opens that person's page. **A name to find someone:** a box
  that leaves only the names holding what is typed (any part of the full name, any case), and only the families with one. Laid when the
  window opens and again only when somebody has come or gone (the roster's count or the living's changed) — a thousand names are not
  laid again for nothing.
- **The valley** — `TheValleysHistory()`, a row a line: the year once, its sentences beside it; *"Nothing the valley keeps has happened
  yet."* before anything has. Written once a game day while shown.
- **The two links piece 3 left:** a founder's card in the Records window opens their page (its tooltip, their life, says so); and any
  passing banner shown while the valley is empty (`EmptiedAtTick` — the last one's banner, D313) offers *"Read the valley's history"*,
  which opens the Chronicle on The valley.
- **Probed:** `chronicle:` — the column's word opens it on People; every villager laid once, a family a box; laid again on a roster
  change and not otherwise; a search leaves one family and only names holding the text, and clearing it brings everyone back; a name
  opens their page; The valley a row a line; the window inside its width; a posed founder's card opens their page; the banner's link opens
  The valley. ⚠️ **The link's showing only while the valley is empty is not probed** (the probe's village is alive) — it reads
  `EmptiedAtTick`, the sim's own derived answer.

### 3.9 ✅ The village tree as built (D1154, piece 5)

- **The sim gives the lines, the view draws them.** `SimWorld.TheVillageTree()` returns `TreeLine`s — each its kind (the cart, a
  re-founding, a band, a letter, or *not recorded*), its banner, the generation row its heads stand in, its heads as `TreePlace`s (a
  person alone or a couple, the children hung under them eldest first, or a stub), how many it draws in full, and whether anyone in it
  lives. Worked out when the tab is written; nothing kept or hashed.
- **The lines.** Each founding couple is a line of its own, as the mock drew them (*"The Cooper line · with the cart, Year 1"*); so is
  each couple of re-founders (*"… · came to the empty valley, Year N"*). **A band is one line — everyone who came the same day**, as
  the valley's history counts a band — named by its outsiders' surnames (*"The Weaver line · walked in, Year 9"*, two families *"The Weaver
  and Thatcher lines"*): a band's family is not kept apart once its children pair and take another surname. **A relative by letter is a
  line named for the person** (*"Hale Ward · came at a letter, Year 40"*), since their surname may be their partner's by now.
- **Call 7 as written:** a couple is drawn once, under the older partner's **parents**; where those were not recorded, under the
  other's. ⚠️ So **an arrival paired with someone born here is drawn under the born-here partner's parents** — an arrival's parents are
  never recorded — and the arrival is a stub at the head of their own line. Only where neither's parents were kept does the couple stand
  at the head of the older's line (or the younger's, if only they came from outside). The stub is small words under the parents' knot
  on a dashed ink line: the name, and *"→ with the Coopers"* (`SimWorld.WithTheFamily`; the plural is
  `FamilyWords`', *"the Oakeses"*, D1321).
- **Call 9:** born here with no parents kept and no line to come with (an older save's paired generations, §2.5) — a piece of its own,
  headed by plain words, *"Baker · parents not recorded"*, standing in its own generation's row; its children under it as anyone's.
- **A row a generation** (`Villager.Generation`, numerals I, II, III … down the left), and **a child never level with its parents**: a
  place stands at the deeper of its generation and one below its parents' row — a save from before generations were kept (D718) reads 1
  for everybody, and would otherwise draw children beside their parents.
- **Call 6's folding:** each line opens its heads and **two generations below them**; a knot deeper than that is drawn filled
  (`knot-folded.png`) with *"+N below"* under it — N everyone drawn in full beneath, a couple two. A knot is a click that folds or opens
  that couple's children, and the scroll follows the knot so it stays under the pointer. **A line with nobody alive is a bud at the
  foot** (*"The Thatch line · walked in, Year 6 — +4, nobody left"*); a click on it opens the line after the living ones — that click is
  this build's, beyond the call's *"folded"*.
- **The page:** the Records page's own room, 876 × 476, scrolling both ways under one line of how to read it (*"Founders at the top · a
  row a generation · a knot folds or opens a family · a name opens their page"*) — the window is 900 wide since A450, not W13's 784 × 551.
  Laid when the tab is shown and once a game day while it shows, its folds kept.
- **The look** is piece 3's (`PersonTree`'s pieces, now shared: the boughs, sprigs, ribbon slices and family colours), with the banner
  tinted the line's colour (Metamorphous 12, `#f6ecd6`), the folded knot and the bud — A448's pieces, drawn to `family-tree-art.md §3`.
  Under a name, **their age and their longest trade** (*"45 · farmer"*, *"† 63 · woodcutter"*, *"left at 30"*) — the mock's line without
  its birth years.
- **Call 8:** every name is a click that opens that person's page (a stub's too), its tooltip the page's heading; clicks are found by
  where the pointer is, never a button a name. **The person's page has *"Find in the village tree"*** once the hall stands: the Records
  open on the fifth tab, every knot above them opened (their line too if it was a bud), their ribbon outlined and the scroll centred on it.
- **Probed:** `village tree:` — a posed village of four lines laid (12 ribbons, 4 knots that fold and 1 folded, 1 stub, 2 banners, 1
  piece, 1 bud; *"+3 below"*, *"+2, nobody left"*), a row a generation, nothing laid over anything, the knot opening and folding, the bud
  opening its line, a hidden name revealed; the village itself (its buds opened — the probe's valley has emptied by then) laid with nobody
  twice, a name opening their page, and *Find in the village tree* opening the Records on the fifth tab with them on it. ⚠️ **Not probed:**
  the scroll's centring and the knot kept under the pointer (each a frame on), and the link's showing only once the hall stands.

### 3.6 The village tree — the Records window's fifth tab (calls 6–9, D1137)

Joe's *"a village family tree - to the town hall as a new tab"*: **the whole village as one house chart**, a fifth tab, *Family tree*,
after Founders · Collections · Knowledge · Charts. It opens where the Records window opens — once the hall stands (Year 49–58); the
Chronicle (§3.5) is the place from Year 1. **His look: mock A, *"the house chart"*** (`village-tree-mocks.html`, the coordinator's notes;
his references 3 and 5 there, `tree-refs/`).

- **Call 6 — what it shows when it opens.** Founders at the top, **a row a generation** (`Villager.Generation`, kept since D718). It is
  grouped into **lines**: each founding couple, each band that walked in and each villager who came by letter starts a line of its own,
  headed by a banner (*"The Cooper line · with the cart, Year 1"*). The living bright, the dead faded. Each line opens **two generations
  deep**; a couple's knot is a click that folds or opens their children (*"+5 below"*). **A line with nobody left alive is folded to a bud
  at the foot** (*"+12, nobody left"*). It scrolls inside the window (784 × 551); the window does not grow.
- **Call 7 — where a couple is drawn.** A village family is not a tree — a couple has two sets of parents. **Each couple is drawn once,
  under the older partner's parents** (the rule that already gives a household its surname, D467), or under the other's when the older's
  were not recorded; the other partner's name is a link to a small *"→ with the Coopers"* stub under their own parents.
- **Call 8 — a click.** A name opens **that person's page** (§3.1 + §3.2); the page has *"Find in the village tree"*, which opens this
  tab centred on them.
- **Call 9 — his older saves.** Parents are filled in only for the young still at home (§2.5), so on Ashbourne the grown generations'
  parents are unknown: **every one still stands in their right generation row**, and a couple whose parents were not recorded is drawn as
  a piece of its own, marked *"parents not recorded"* — never guessed into place. A new game's tree is whole from the founding.
- **The sim's part is a reader**, not a drawing: `SimWorld.Chronicle*` gives the view the lines, each couple's place (the call-7 rule)
  and the folded lines, from `ParentIds`, `PartnerId`, `Generation` and the children index (§5.1) — deterministic and tested (§8). The
  view lays it out and draws it.
- **The painted pieces are the art lane's and are done** (A448, on `art`, approved by Joe, not merged): ribbons for the living and the
  dead, the couple's knot open and folded, a bark bough with sprigs, the line's banner, the bud — 13 files in `textures/ui/tree/`, woodcut
  like the game's icons. Their sizes, nine-slice margins and how they are drawn (the line's colour on the ribbon's swallowtails; curved
  boughs from the knot) are in `specs/family-tree-art.md` (on `art`) — **the systems lane builds the tab to that sheet.**

## 4. Non-negotiables — and what would break them

- ⛔ **§1.4 — the spreadsheet.** A table of everybody with columns (age, trade, cause) is refused. Lists group by family and lead to a page.
- ⛔ **§1.1 — invention.** Prose from a template that adds what the sim did not decide (*"a kind soul"*) is refused; so is a guessed parent
  (§5.2 refuses on any doubt) and a "reconstructed" family on an old save.
- ⛔ **§1.2 — nagging.** The chronicle never raises a moment of its own and never stops the clock; it is read when the player wants it.
- ⚠️ **Tone.** The words are the narrator's, as the log's are (D232) — past tense, plain. The elder's voice (§4's idea 1) is a separate
  item and does not speak here.

## 5. The sim — what is kept, hashed and saved

### 5.1 Parents, from now on (call 1)

- ✅ *(Built, D1138.)* `Villager.ParentIds` — two villager ids, **the lower first**, **set once in `TryBirth`** from the couple it already finds, `init`-only in spirit (never
  changed after); `(0, 0)` for a founder, a nomad, kin by letter, and anyone whose parents were not recorded. Saved as an optional
  `parents` key (absent = not recorded), so **the save format stays 13** and every save of his opens.
- **⭐ Saved, not hashed — `Generation`'s footing** (D718, `HouseTierTests.TheGenerationIsSavedAndNotHashed`): a statistic. With the kin
  bar (call 2) the sim reads it, and **what it decides — who pairs with whom — is `PartnerId`, which is hashed**: the flag a rule latches is
  what gets hashed (D676's shape), so a divergence in the links shows at the next pairing it changes. A guard asserts the gap, as the
  generation's does, so nobody "fixes" it unread.
- **Derived, never hashed, rebuilt on load and kept where births happen** (CLAUDE.md, D335): a children-of index (id → children), for the
  trees (§3.2, §3.6) and the *"four children, two living"* clause.

### 5.2 The fill-in on load (call 1)

✅ *(Built, D1138 — `SimWorld.ParentsCertainOf`; whether a save is older is read from the world's `chronicle` key, not per
villager, since a founder's absent `parents` means "none".)* A save **without** the `parents` key on a villager runs §2.5's rule for that villager on load — the one couple on their household's list
alive, aged 18–40 and of their surname at their birth — and fills in **only when exactly one fits**; everybody else stays *not recorded*.
It is a function of the saved state, so the same save loads the same way every time. ⚠️ It runs **only** for a villager the save did not
give parents to: a save written by the new build carries its own, and is never re-guessed.

### 5.3 The four smaller facts (call 5)

✅ *(Built, D1138.)* All **statistics — saved as optional keys, never hashed, no golden moves**, each kept from the build on (an older save reads *not kept*;
the world keeps `ChronicleKeptSinceTick`, the load's tick on such a save):

| Fact | Kept as | Read by |
|---|---|---|
| when a couple paired | `Villager.PairedAtTick` (both partners), set in `MoveInTogether` | *"Paired with Hal Cooper in Year 31"* |
| when a trade was mastered | `SkillProgress.MasteredAtTick`, set with `MasteredHere` in `SkillSystem` — the one place a mastery happens *here*; the founding's and a re-founding's masters arrived holding it and read *"a master"*, no age | *"a master by 34"* |
| the death's sentence | `Villager.Epitaph` — the line `MortalitySystem.Kill` already narrates, kept on the dead | the last clause of a life; the stone |
| the valley's hard years | `HardYears` — `(year, kind)` for each dry year (at its frost), blight year (its blackening) and fire that burnt something (one put out at a well is not), once a year a kind; saved under the world's `chronicle` key | §3.4 |

### 5.4 Goldens and the hash

- **Calls 1, 3, 4, 5 move no golden**: nothing hashed changes (§5.1, §5.3); `HowOftenTheRecordsAreKeptChangesNothingAboutTheVillage`'s
  shape — a village with the chronicle's keeping on and one with it off hash alike — is the guard that matters most.
- **Call 2 (the bar) moves a golden only where a kin couple formed in it**; each one that moves is proven by ablation (the bar off gives the
  old hash back exactly, D804).
- `SaveLoadTests.Fields` names every new field (D1059's trap: a new saved field runs `SaveLoadTests` with its own tests).

## 6. Marriage between kin (call 2) — ✅ built (D1141)

Today `HouseholdSystem.FindPartner` takes **the lowest-id unpaired grown villager of another household** and refuses only the seeker's own
household. **That already bars siblings and the host family of kin by letter, completely** (§2.4) — D865's two cases cannot happen. What it
lets through is **first cousins, and an aunt or uncle with a niece or nephew** — about one couple in twenty in his long villages, late. With
parents kept, a bar on those is one more condition in that loop: *no grandparent shared, and neither one's parent is the other's
grandparent*. **What it must keep:**
- **§1.1 — said, not silent.** A grown villager who waits because everyone free is kin is told on their card: *"Waiting for a partner —
  everyone free to pair is kin."* Never a single villager with no reason.
- **§0.1 — never stranding a small village.** The bar can only delay a pairing to the next year's look (the seeker stays seeking); it never
  kills. Measured (§2.4): each of the four kin couples had 1–4 unrelated villagers free the same day.
- **It sees only what is recorded:** in a new game from the first births; on his saves once today's young have grown children (§2.5).
- **Kin by letter** are a relative of unknown degree. Today's rule already keeps them from the host's unpaired children; the host's
  *grandchildren* (in other households) are not barred, and §1.1 says not to guess a degree the sim does not know — so they are left as they
  are.

## 7. Slices — each its own commit or slice, played before merge

1. ✅ **The sim's facts** (D1138) — parents at birth, the fill-in on load, the children index; the four smaller facts; `TheStoneSays`' fever;
   the readers that write each page's sentences — `LifeHeading`, `LifeOf` (§3.1), `TheValleysHistory` (§3.4), in `SimWorld.Chronicle.cs`.
   **No golden moves.** `ChronicleTests`, nine, red-checked. ⚠️ The history leaves out what came with the founding (tick 0's masters and
   buildings — the Founders tab tells them), and nothing reads the readers on screen until piece 3.
2. ✅ **The bar** (D1141) — `SimWorld.AreKin` (a parent, a grandparent, or one's parent the other's grandparent shared; unrecorded is
   nobody's kin) asked in `FindPartner` after the same-roof rule, which still keeps siblings apart; `SimWorld.PartnerNoteFor`, the card's
   *"Waiting for a partner — everyone free to pair is kin."*, from the same `FindPartner` (one definition), kept by the view for the tick.
   **One golden moved** (`SkillTests`' unshipped fifty years), proven by ablation. `KinBarTests`, four, red-checked. ⚠️ Siblings whose
   grandparents are known share those too — the parent-shared clause is only seen where they are not (an older save's young).
3. ✅ **The person's page** (D1146, §3.7) — life and tree, from a villager's card, the cemetery's names and a stone's click (the map's grave
   picking). `SimWorld.FamilyOf`; `PersonPageTests`, two, red-checked; the probe's `person page:` and `stones:`. **No golden moves.**
4. ✅ **The Chronicle window** (D1150, §3.8) — People and The valley, in the windows column; the empty-valley moment's link; a founder's
   card opens their page. `SimWorld.TheFamilies`; `ChronicleWindowTests`, one, red-checked; the probe's `chronicle:`. **No golden moves.**
5. ✅ **The village tree** (D1154, §3.9; calls 6–9, D1137) — the Records window's fifth tab, the reader of §3.6 and its drawing to
   `family-tree-art.md`, with A448's pieces (merged from `art` at Joe's word first). `SimWorld.TheVillageTree`; `VillageTreeTests`, four,
   red-checked; the probe's `village tree:`; the person's page's *"Find in the village tree"*. **No golden moves.**

**Not a Phase 6 gate item** — D963 placed it after W13 and before Phase 7's variety; the gate's walk can run beside it. **For the art lane
(D774):** the window's head and icon, the tree's lines and a mark for the dead and for *not recorded*, the founders' mark — asked, not
drawn.

## 8. Tests (red-checked, D326; counted)

- parents set at a birth equal the couple the birth gate found; founders, nomads, kin read `(0, 0)`; saved and loaded; **not hashed** (a
  village with them zeroed hashes alike — the gap asserted);
- the fill-in: a posed household with a living child, a dead child, a taken-over house (the old couple dead, a new couple of another
  surname), and an ambiguous case filled with nothing; a save written by the new build is never re-guessed;
- the children index after a load equals the one kept through births;
- each page's sentence for a founder, a nomad, kin, a child born before the records, the gone, each cause of death (fever's included);
- the history's years from a posed village (a hard winter, a band, a first master, a lost technique, the hall, the empty valley);
- ✅ *(`VillageTreeTests`, D1154)* the village tree's reader (§3.6): a posed three-line village gives the lines (a founding couple, a band, kin by letter), each couple
  once under the older partner's parents and a stub under the other's, the older's unrecorded parents passing it to the other's, a line
  with nobody alive folded, and on a posed older save the paired generations as pieces marked *not recorded*, each in its own row;
- the person's page (§3.7): a posed lineage gives each one's partner, parents and the partner's, grandparents as far up as kept, children
  and siblings eldest first by birth (one noted out of order), the grandchildren counted, and the founders behind them — never the person
  themself, none for an in-law whose parents founded nothing;
- the Chronicle's families (§3.8): a posed valley gives every villager once, the families with anyone living first by surname, a family
  with nobody left after them though it sorts first by name, and inside each the living then the gone, eldest first (one noted out of
  order);
- the bar (if built): cousins and an aunt or uncle with a niece or nephew refused, siblings still refused by the household rule, the next unrelated seeker taken, the waiting sentence; a village with only kin free waits, nobody dies
  of it.

## 9. ✅ Joe's calls — all as recommended (D1132, *"All as recommended"*)

Five, each with a recommendation; *"all as recommended"* or by number. Nothing is built until he answers.

1. **Keep each child's parents from now on — and on his saves, fill in only what is certain.** *What he'd see:* every child born from
   this build has its parents on its page and in its tree. On a save of his, at the load, **the young still living at home get their
   parents** (36 people on Ashbourne, 33 on Hollowmere — checked against the truth in 315 cases, never wrong), and the grown, paired
   generation reads *"born here, before the valley kept its families."* **Recommended.** *Or:* from now on only — his saves show no families
   until new children are born.
2. **Keep cousins from pairing — first cousins, and an aunt or uncle with a niece or nephew.** ⭐ **Siblings already can't**, measured and
   explained in §2.4 (D865's worry was wrong): nobody leaves home except by pairing, so unpaired siblings always share a roof, and the
   same-roof rule already stops them. Cousins slip through: **about one couple in twenty** in his long villages, late in the run. *What he'd
   see:* those few pair with someone else instead. A villager whose only free match is a cousin waits, and their card says so: *"Waiting for
   a partner — everyone free to pair is kin."* Nobody was stranded in the measured cases. In a new game it works from the first births; on
   his saves it starts in about 40 years of play. **Recommended.** *Or:* no rule, and the chronicle just says *"cousins"* on their pages.
3. **One *Chronicle* window from Year 1, not behind the town hall.** It has two pages. **People** lists the families, each name opening that
   person's page. **The valley** is the run's history, a year at a time. It also opens from a villager's card (*"Their life"*), the names on
   the cemetery's card and a grave on the map, the Records window's founders, and as the closing page when the valley empties. The Records
   window stays as it is, his to revisit. **Recommended.** *Or:* a fifth tab in the Records window, which only opens once the hall stands
   (Year 49–58).
4. **The family as a small drawn tree around one person**: their parents and their partner's, the couple, their children, with the
   grandparents named above, and every name a click that moves the tree to that person. It is not one giant tree of the whole valley, which at 1,000 people would be a
   spreadsheet. **Recommended.** *Or:* the family as lines of names (*"Parents: Otto and Mira · Partner: Hal · Children: Tom (died at 3),
   Edda, Will, Rose"*). That's cheaper and needs no drawing.
5. **Keep four small things from now on, so a life reads fully**: the year a couple paired (*"paired with Hal in Year 31"*), the age a trade
   was mastered (*"a master by 34"*), the sentence said at a death (*"froze to death on the walk back from the north woods"*, which today is
   lost at the next load), and the valley's hard years (*"Year 23 — a dry year"*: dry years, blights, fires; today only the next one is
   kept). **Recommended — all four.** *Or:* none, and the pages say less: no year, no age, no where.

### The village tree — ✅ calls 6–9, all as recommended (D1137, *"All as recommended"*); the look, *"A, the house chart"*

6. **What it shows when it opens:** founders at the top, a row a generation; a line for each founding couple, band and relative by letter;
   the living bright, the dead faded; two generations open, a couple's knot folding their children; lines with nobody alive folded at the
   foot. *Or:* everyone open, and scroll.
7. **Where a couple is drawn:** once, under the older partner's parents (the surname rule), the other's name a link. *Or:* in both places.
8. **A name's click:** that person's page, which has *"Find in the village tree"*. *Or:* the tree only re-centres.
9. **His older saves:** everyone in their right row; families whose parents were not kept stand as their own pieces, *"parents not
   recorded"*. *Or:* hidden until recorded.

**The look:** of three mocks — A the house chart, B a painted tree with the founders at the root, C A on a 150-year run — **A**. Painted
by the art lane (A448), in its direction B, woodcut.

**What does not change, whichever he picks:** his saves all open (the save format stays 13); no village plays differently except for call 2's
few cousin couples; no golden moves except where call 2 refuses a couple, and each of those is proven by taking the rule out. It is not on
Phase 6's gate list: D963 placed it after W13, and the gate's walk can run beside it.

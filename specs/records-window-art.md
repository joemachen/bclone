# The Records window — its design (A450)

> **Status: ✅ built on `art` (A450, 2026-12-11); ⭐ merged into `main` at Joe's word (A451, *"Merge art now"*, `5ebf88ee`); not pushed.** *(Read "⏸️ the merge into `main` at Joe's word" until A451.)* Joe's direction, in the
> coordinator's session: *"I've added "D:\Projects\bclone\UI-records window mockups" that has an .md file and nano banana
> generated images to use as reference. the .md file does not have to be followed prescriptively … you can push back
> where it makes sense."* His six calls, answered *"All as recommended"*. What it redesigns: W13's window
> (D1120–D1125, `town-hall.md §12`), which he called *"it works. i dont love the design"* (D1125).
>
> Owner: Joe + Claude Code · Files: `src/Kith.Game/Main.RecordsWindow.cs` (the window), `RecordsCharts.cs` (its drawn
> pieces), `Main.RecordsProbe.cs` (the `records:` probe line). **The first file is outside HANDOFF's art table**;
> his *"All as recommended"* answered a question that listed it. **No sim, data or test file changes.**

## 0. What the mockups asked, and what this does with it

The folder (his, untracked, read and never touched) holds a page of suggestions and four Gemini pictures. Every claim on
the page was checked against the sim and the log before anything was drawn (the coordinator's notes,
`art-records-redesign.md`). **Taken:** headline figures over the charts, labelled figures for counts, sentences for
people, a standing for each technique that is never carried by colour alone, the knowledge table's columns, a sort that
puts what needs the player first, a counts strip, shelves in a grid with one plain silhouette for what is not met, a
bar for each shelf's share, folding, a short-record note on the charts, food in two charts with shading, *"lasts N
seasons"*. **Pushed back on, and why:**

| The page asked | Done instead | Why |
|---|---|---|
| Blackletter for the title, a plain face for the rest | Metamorphous for the title, tabs and heads; Grenze Gotisch for the body; Cardo for figures that stand alone | The game's settled rule (`hud.md §12`; D879, D881, D883) — the page had it inverted |
| Each founder's living descendants | Dropped (call 1) | Parents are known for 33 of Hollowmere's 94 villagers and every founder's known children is 0; surnames mislead (Potter 42 with in-laws, Sawyer 0). The Chronicle's family tree is where it belongs |
| A portrait on each founder's card | The trade's painted icon in a ring | No villager has a portrait |
| Click a founder for their life | The card's tooltip is `LifeOf(v)` | The person's page is the Chronicle's piece 3 |
| Who built the first of each building | Dropped | Not kept |
| *Exposed* by age (an old holder) | Exposed is a count: one thing stands between it and its loss | Nothing in the sim makes a loss a chance; age is shown, decides nothing |
| A dimmed Family tree tab now | Not shown (call 6) | It comes with the Chronicle, which builds it onto this row |

## 1. The window

**900 wide** (W13's 760), so a table of five columns reads without wrapping; inside 1280 at the 80 % floor (the probe
measures it). A page stands as tall as it needs **up to 500, then scrolls**; the window at most **620** — so Founders,
which needs about 400, never stands in an empty frame. Things sit on **plates**: a 7 % wash of the window's ink and a
30 % hairline, small margins — ⚠️ not `CardSkin`, whose card margins stood seven tiles 1,040 wide.

## 2. Founders

One line for what they left — *"Four founders. 90 born or come here since; 76 alive."* — then a card a founder,
four to a row (A633 — a valley settled again has eight and more): **the
trade they gave most years to, in a ring** (its painted icon), the name in the heading face, *"Year 1 to Year 42"*, how
it ended (*"died of old age at 62"*, *"still living, at 40"*, *"left the valley at 31"*), a pen flourish, then three
lines each under its icon: **the trade's years** (the sim's sentence), **what they worked out** (the library's record
names its finder, D258; without a record, the first knower noted) or a faded *"no technique worked out"*, and **where
they lie** (faded when *"in no cemetery"*). Under the cards, **a mark for every soul since** — inked for the living,
faded for the gone — *"everyone since"*.

## 3. Collections

**Buildings, Fields and beasts, Gifts** (call 4) — techniques and masters are on the Knowledge tab now, and a closing
line says so. Each shelf's head is a fold — *"▾ Buildings — 24 of 35"* — with a bar for the share met; **the gifts start
folded**. A grid of seven: what is met first, **by the year it was first met** (*before the records* first), each tile its
painted icon (`buildings`, `goods`, or `beasts` for one kept), its name and year; what is not met after, **one plain
silhouette** — a house outline, or a ringed *?* for a field or beast — so no shape is given away. A tile's tooltip
says what the year means (*"first raised in Year 37"*).

## 4. Knowledge

### 4.1 The standing

| Standing | When | Mark | Words |
|---|---|---|---|
| **secure** | known, and two or more stand between it and its loss | a full seal, green | *secure* |
| **exposed** | known, and exactly one does | a ring half filled, the warned ink | *rests on Yvenel alone* / *rests on library 2 alone* |
| **lost** | was known, now is not | a cross, red | *lost* — and a line under it |
| **not worked out** | never known | a dash, faded | *needs a master fisher [of 30 years]* |

**What counts** is exactly what `KnowledgeSystem` asks before it lets a technique go: **each living soul who carries it**
(`SimWorld.Carries` — a master, a W5 tacit carrier, a W11 carter-taught) and **each open library that keeps it**
(`!Closed && Holds`). `StandingOf` is that count and nothing else. ⭐ **The real find on Ashbourne, Year 69:** *Reading
the bed* and *The old remedies* are held by nobody living and kept by library 2 alone — today's window gave no warning;
this one sorts them to the top, *"rests on library 2 alone"*.

### 4.2 The techniques table

Columns **craft · technique · held by · written · standing**, sorted **exposed, lost, secure, not worked out**, under a
counts strip of the four marks. *Held by*: one name and age; *"3 hold it · best Quinren, 38"* (the tooltip lists them);
*"nobody living"*; *"—"*. *Written*: the open libraries keeping it; **"· needs mending"** in the warned ink when one of
them is Failing or worse — a ruin is closed (`SimWorld.Condition.cs`), and what it keeps stops counting that day;
*"cannot be written"*; *"not written"*. **A lost row** adds a line: *"last held by Silar Wright, who died in Year 58 ·
comes back with a master fisher raised here, or the carter"* — the year a technique was lost is not kept, the last
holder (`LastKnowerIds`) is, and when they went is theirs.

### 4.3 The masters table

Every trade: **its living masters** (*"3 · best Dovwis, 56"*), **its first master** (Collections' old Masters shelf,
*"Penron Potter, before the records"*), and **the sim's own warning** — *"only Agmyr, and old"* in the warned ink when
`KnowledgeAtRiskNote` (D147's one place) says so, its words in the tooltip. Sorted: warned, none living, the rest, none yet.

## 5. Charts

### 5.1 People

Three **headline figures** in Cardo from today's count — living, children, old — then one chart: the three lines **placed
by the day each was counted** (so a lookback and the food charts line up year for year), gridlines at 0, half and **a
round top** (80, never the axis maximum as a figure), **each line's name at its right end**, year ticks. Under it on the
same years, **each year's comings and goings** — born or came up, died or left down — and a sentence: *"In these years 15
were born, 1 came up the valley, 6 died and 0 left."* The old line is drawn only where the old were counted (D1126), and
the sentence says when that record began.

### 5.2 Food

Three figures: **in the stores · lasts 2 seasons** (`FoodTheVillageHolds`, the top bar's own number and runway words),
**brought in so far this year**, **eaten so far this year**. The stores on a chart of their own; brought in and eaten on
another, **shaded green where more came in, red where more was eaten** (a stretch where the two run together has no room to
shade and is not drawn, D1312). ⭐ **A stretch before a record was kept is
hatched** and says *"no record before Year 91"* in a clear gap in the hatching (call 5), so an older save's empty years
read as unkept, not as nothing.

## 6. The Family tree

Not shown until the Chronicle builds it (call 6). **The tab row has room for a fifth**; the Chronicle's slice 5 builds its
tab onto this layout (`chronicle.md §3.6`, `family-tree-art.md`).

✅ **Built by the systems lane (D1154, `slice/chronicle-tree`):** *Family tree* is the fifth tab on this row — the whole village as
one house chart in the page's room (876 × 476, scrolling both ways), drawn with A448's pieces (`chronicle.md §3.9`).

## 7. Inks

All the window's own (`UiLook`): Text, Faint, Ghost, Known (green), Warned, Refused (red), Stamp, Empty. **No new
colour.** The drawn pieces (`RecordsCharts.cs`) are stand-ins in that idiom until anything is painted for them — none is
asked.

## 8. The probe

`records:` poses the window at its fullest — eight founders with the longest names, every shelf full and its met entries
in **descending** years (so a sort that does nothing is seen), a technique of every standing, every trade warned or
not, eighty years of charts on a village older than its records — and checks: each tab inside the game's width and 620;
eight founders named; three shelves headed, two open (the gifts folded), a silhouette, met by their year with the blanks
after; the standing rule on seven cases; the techniques sorted; the lost line and the masters' warning shown; the people
chart's three lines with the old only where counted; the flow chart shaded; the food's stretch before its record; round
tops at 78, 7,416 and 3,169; and *View records* opens it. Red-checked: twelve breaks (A450).

## 9. For the systems lane — not built here

1. ⚠️ **A real bug, older saves only:** *House, Year 83* and *Stone cottage, Year 79* on Hollowmere are wrong.
   `NoteWhatStands` notes the oldest *standing* home, every early home had been rebuilt (manors Years 74–77, a cottage
   79), and the fill-in's "a home proves a Home" is a `TryAdd` that loses. His save already stores the wrong years, so
   the fix must correct them on load (`SimWorld.Records.cs`).
2. *Optional:* the standing as a sim reader beside `KnowledgeRoster`, so another screen can ask it.
3. *Optional:* keep the year a technique was lost.
4. Each founder's descendants wait for the family tree.

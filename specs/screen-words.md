# The screen's words — what the screens review found the screen saying twice, or saying wrong

**Status:** ⭐ B1 (the words) merged into `main` under Joe's overnight word (2026-12-17 23:35) — built D1286, merged `d504bb1d`
(D1287). Not pushed. ⭐ B2 (the windows) merged too — built D1288, merged `8bb70b65` (D1289), not pushed; ⭐ B3 (the style rules) merged too —
built D1290, merged `477358a8` (D1291), not pushed. All of it pushed 2026-12-18 (`5d91bd93`). ⭐ Finding 34, *Herder*, built at Joe's word
on `slice/herder` (D1294). *(Read "🔨 B1 built… Not merged" until D1287; "B2 … to come" until D1288; "🔨 B2 built on
`slice/review-windows`" until D1289; "B3 … to come" until D1290; "🔨 B3 built on `slice/review-style`" until D1291.)* *(Read "not pushed" until D1308: every commit above is on `origin/main`, which reached `5195c89b` on 2026-12-18.)*

**Why this exists:** the screens review of 2026-12-17 (`review-screens-words.md`, in the coordinator's notes folder) opened every
window, card and tooltip on a copy of Joe's Ravenscar (Winter, Year 70, 75 villagers). It found 35 faults, 27 of them the systems
lane's. The rule behind every fix here: **a number or a word on screen says what it is, once, the same way everywhere.** None of
these changes the sim's behaviour; the goldens hold that.

## B1 — the words (this slice)

| # | What the player saw | Now |
|---|---|---|
| 1 | The strip said firewood 971 while its ⚠ and the woodcutter's card said 1,002, with nothing to say which count was which. | Every good's number on the strip has a tooltip naming what it counts: *"971 firewood in the stores; 1,002 held in all, with what lies on the ground, waits at the huts and is being carried."* A shortfall's reason follows it. The limit sentences group their numbers (*1,002*, not *1002*), and the clearing's sentence uses the limit's own count, not the stores alone. |
| 2 | A card's Settings fold repeated a status line that contradicted the card's top: *"chapel 1 is working."* under *"No priest — the chapel holds no services"*. | The fold speaks only of the map's idle ring: *"Stopped — the map rings it while its marker is on."* or *"If it stops, the map rings it while its marker is on."* The top line alone says how the work goes. *(Badges since A640: "Stopped. The map shows its badge while its marker is on.", "If it stops, the map shows a badge over it while its marker is on.", "Stopped. Its badge is turned off in Settings.")* |
| 3 | The needs row said *Cold* (amber) for a villager a tenth of the way to freezing; *Water* was the need's name. | *Warm*; *Chilled* below half the way, plain; *Cold*, amber, from half. *Watered* / *No water*. |
| 4 | The household card said *"they shop at granary 2, 14 tiles away"* above *"2 to the granary"* and *"0 tiles to work"* for a house of two workers. | The foot is said as what it is, the plot chooser's reasoning on the day it was sited: *"Brook Manor — its plot picked for 3 tiles to the nearest granary, facing…"*. A walk of zero (a term with nothing to measure, D72) is left unsaid. |
| 7 | *"75 villagers · 42 adults · 25 children · 12 students · 8 elders"*, with no word that the students are among the children, or that the elders aren't among the adults. | Each headcount has a tooltip: *"12 of the 25 children are at school — counted among the children, not beside them"*; *"42 adults, not counting the 8 elders — 50 of the village are able to work (Professions)"*. |
| 8 | The Menu said *Log* and *Valley*; the windows were titled *Village log* and *The valley*. The Menu's tooltip left out the Chronicle and Records. | The Menu says the windows' own titles. Its tooltip names all of them. |
| 10 | A child's card said *"A child — too young to work"* over a greyed dropdown offering a trade; the greyed Workplace button said *"Open their workplace's card"*. | No trade dropdown under working age. The greyed button says why: *"Jeslan is at school"*, *"…is too young to work"*, *"…has no workplace"*. |
| 11 | The barn's build card said it kept cattle for meat and leather; the tailor's, that it sewed leather. | *"…a herd… cattle, sheep, pigs, hens or goats, for meat and leather, milk, wool or eggs"*; *"…leather or wool into coats…; a wool coat keeps out more of the cold"*. In the data and in the sim's own defaults. |
| 12 | A loaded village opened on a blank log. | Its first line, muted: *"Opened from the save at Winter, Year 70 — what came before is in the Chronicle."* (A log filter's redraw clears it, as it clears the log's warnings.) |
| 13 | The library shelf said *"Trapping / hunting · Holdyl, Year 28"* beside *"+15 % to hunting"*. | Every technique's shelf says its gift: *"hunting — snares set by the fields"*, *"herding — a herd breeds 25 % sooner"*, *"building — teaches the cobbled road"* (the guard found the last). |
| 14 | *"Raise it under Stock limits"*, a window that has been *Stores* since call 8. | *"Raise it in Stores."*, and *"(the Stores window)"*. |
| 19 | Every date said *Fall*; the build cards and the wild said *autumn*. | One function, `SeasonRules.Named`, says *Autumn*. The enum keeps its name, because saves and the season icons are keyed by it. |
| 23 | *Move* and *Paint land* had no tooltip until held. A relight blanked every unlit tool's. | Each keeps its resting words; *Move* says *"R turns it"*. |
| 29 | *"1 armfuls"*. | *"1 armful"*. |
| 30 | The build queue's tooltip said *"house (being repaired), being repaired"*. Its Work column's *"0/12"* had no unit and no tooltip. | Said once. The Work cell's tooltip: *"Work: 3 of 12 shifts of a builder's work done — about 3 of a builder's days to go."* (four shifts a day, the clock's own). |
| 31 | Each river neighbour's paragraph ended with the same sentence about setting the post's orders. | Said once, on the first. |
| 32 | *"About 50 boats in 100 carry sheep."*; the post's tooltips started lowercase. | *"About half the boats carry sheep."*, through a helper for every share; capitalised tooltips. |

**Not done in B1, and why:**
- The category tooltips (23): naming a category's buildings would spoil unlocks (D502) unless it read what is known. That's B3.
- One spelling for *labourer* (19): the game says *Laborer* in Joe's own words (D188); left for him.
- *Herder* for *Herdsman* (34): the review said *"if Joe wants it"*; left for him. ⭐ **Joe, 2026-12-18: *"herder instead of heardsman"* — built on
  `slice/herder` (D1294), merged at his word (`2e1c3296`, D1295), not pushed.** The trade's name and plural (*herder*, *herders*: Professions, the cards, the villager's panel), its years
  (*"as a herder"*), the barn's build card, the creamery's lore line and every sentence the sim says of him; the trade's icon is
  `trades/herder.png`, since the view finds it by the trade's name. **The key a save writes stays `Herdsman`** (`JobKind.Herdsman`, 13,
  and the data's `grown_by`): a save names the trade by it, so renaming it would refuse every save. Guarded by `HerderTests`. The
  specs' history, the probe's own lines and the code's names keep *herdsman*; this note and `livestock.md`'s say which word is shown.

## B2 — the windows (⭐ merged under Joe's overnight word, `8bb70b65`, D1288–D1289; not pushed)

| # | What the player saw | Now |
|---|---|---|
| 5 | Build queue opened at Joe's remembered x 1077, 405 wide in a 1422 room, with its ✕ and ▲▼ off the screen. The Menu's windows kept only a 60 px handle on; the windows of their own were kept wholly on. | Every Menu window is kept **wholly** on screen, by the same rule (`WhollyOnScreen`), every frame and on every drag. Joe's rule: *"all windows/panels … should not be able to"* leave the game's window. A remembered place off the edge comes back on at the next frame. |
| 6 | *"Tell me no more of this"* had no way back once its banner went. | *Settings → Alerts* lists every kind told no more of, this game, a tick each. Untick one to have its banner again. It is rebuilt when Settings opens and when a banner's tick changes. |
| 21 | Full screen sat under *On the map* and the UI size under *Size*, where the title's Settings has both under *The window*. *About this run* (tick, seed, three paths) was the last thing on the player's Settings. | *The window* comes first: full screen, UI size, reset window positions. *About this run* folds shut as *For a bug report ▸*. |
| 22 | A store card 772 tall covered the tool bar with its foot. | A card fits the room above the tool bar, as Stores and Lore do (D1260), and its foot is kept above the bar. It may still lie over the top strip while it is read, as Stores and Lore may. ⭐ Only until it is dragged (D1312): this put a dragged card back above the bar every frame. |

**Guards (the probe):** *menu:* poses Build queue at the right edge and wants it kept wholly on. *windows fit:* works a card's room out
above the tool bar on its own (not by the game's `BarFor`) and keeps a card's foot above the bar. **Red-checks 2 / 2 lines** (three
mutants: the 60 px handle; and a card's height and its fit not counting the bar, which were in together and score as one red line).

## B3 — the style rules (⭐ merged under Joe's overnight word, `477358a8`, D1290–D1291; not pushed)

| # | What the player saw | Now |
|---|---|---|
| 24 | Percents two ways: *"2 % worn"*, *"+10 % to foraging"* beside *"larder at 92%"*, *"50% quicker"*. | **One way: `92%`**, the number against its sign, in every string the sim or the view writes (64 places). `WordsTests` holds it. A store's *"714 of 1000 used"* is grouped like every other count. |
| 18 | *"barn 1 is working."*, under *"Barn 1's pasture…"* | Every card status starts with a capital, in the one place it is written (`Status`). |
| 15 | Two families of header: ✕ *"Close"* against *"Close this window"*; a ⋮⋮ grip with no tooltip; titles *"the records of town hall 1"*, *"trading post 1"*. | Every ✕ says *Close this window*, and every grip *Drag to move this window*. Every title starts with a capital: card titles shown capitalised, while the rename field still starts from the name as named (clicking away commits it). |
| 16 | *TYPE · ASSIGNED / MAX*, *RESOURCE · LIMIT* in capitals; *good · sell above* in lowercase; *Name · Age · Trade* in sentence case. | **Sentence case for every heading**, and one word each: *Trade* (was TYPE), *Good* (was RESOURCE). Professions' tooltip says *Asked for*, the spec's words, not *Wants*. |
| 17 | A household's list read *Forester* beside *student*; the on-the-ground tooltip *"28 Firewood — …"*. | **Lowercase inside a sentence or a list, a capital only at a row's head.** Both now lowercase. |
| 9 | A good with none held read **—**, a hair from the group toggle's **–** for *some*. | None reads a dimmed **0**, so a dash means only *some*. |
| 23 | Category tooltips said nothing new (*"Works: the buildings the village knows"*). | Each says what its group is for. No building is named, so a tooltip never tells of one the village has yet to learn (D502). |

**Guards.** `WordsTests` (a test) holds the percent. The probe's *school:* line poses one card, and wants *"Trading post 1"*, a rename
from *"trading post 1"*, and *"Barn 1 is working."* (*"town hall 1"* until D1296, when the hall lost its number).

**Left for Joe:**
- **20, the tool bar's categories.** The review's rule (raw sources in Resources, workshops in Works) would move the tailor's shop
  back to Works, where Joe moved it out (D665: *"move the tailor from the works menu into the resources"*). ⭐ **Joe, 2026-12-18:
  *"use the rule for the sawpit and mason's yard, but leave the tailor where i put it"* — built on `slice/bar-and-names` (D1296), merged at his word (`c806a3b2`, D1297), not pushed.**
  The sawpit and the mason's yard moved from Resources to Works; the tailor's shop stays in Resources. The probe's *categories:*
  line holds all three. ✅ **One building broke the rule the other way:** the clay pit (a raw source: it digs clay out of the bank,
  no input) was under Works. ⭐ **Joe, 2026-12-18: *"move it"*** — under Resources since D1302, the kiln still in Works; the
  probe's line holds both. The Food tab's mill, bakery, brewery, creamery and smokehouse are workshops too, but
  the rule is Resources against Works, and Food keeps its chains by design (D522).
- **25, the "1" after a building there is only one of.** The number is part of the stored, saved name that every sentence, the log
  and a player's rename use. Dropping it while only one stands means renaming a building when a second goes up. ⭐ **Joe, 2026-12-18:
  *"drop the "1" only for buildings a village can have just one of, like the town hall"* — built on `slice/bar-and-names` (D1296), merged at his word (`c806a3b2`, D1297), not pushed.**
  The kinds the data marks `singleton` are named without a number: **the town hall, the great library, the fountain and the Shining
  Rock** — no second of them can stand, so no name ever changes when one goes up. Every other kind keeps its number (wells,
  libraries, cemeteries, barns). **The stored name:** a new one is born *"town hall"* (its site *"town hall (building)"*); a save
  from before stored *"town hall 1"*, and loading rewrites exactly that — the row's word, a space and digits, with the site's
  suffix — to the word alone (`BuildingsCatalog.NameAsItReadsToday`), for the hall, the great library, the fountain, the Rock and a
  singleton's site. Anything else is kept word for word. None of the four takes a rename today; a site's rename is stored apart
  from its born name and never rewritten. The log's old lines keep *"town hall 1"*: they are history. Names are not hashed (a
  workplace's rename is, and it is untouched), so no golden moves. Guards: `OnlyOneNameTests`.
- **15's rest:** one header builder for every window, with a fold on each, is a refactor of its own. The grip's glyph (⠿ against
  ⋮⋮) is the art lane's.

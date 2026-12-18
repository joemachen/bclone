# The screen's words — what the screens review found the screen saying twice, or saying wrong

**Status:** ⭐ B1 (the words) merged into `main` under Joe's overnight word (2026-12-17 23:35) — built D1286, merged `d504bb1d`
(D1287). Not pushed. B2 (the windows) and B3 (the style rules) to come. *(Read "🔨 B1 built… Not merged" until D1287.)*

**Why this exists:** the screens review of 2026-12-17 (`review-screens-words.md`, in the coordinator's notes folder) opened every
window, card and tooltip on a copy of Joe's Ravenscar (Winter, Year 70, 75 villagers). It found 35 faults, 27 of them the systems
lane's. The rule behind every fix here: **a number or a word on screen says what it is, once, the same way everywhere.** None of
these changes the sim's behaviour; the goldens hold that.

## B1 — the words (this slice)

| # | What the player saw | Now |
|---|---|---|
| 1 | The strip said firewood 971 while its ⚠ and the woodcutter's card said 1,002, with nothing to say which count was which. | Every good's number on the strip has a tooltip naming what it counts: *"971 firewood in the stores; 1,002 held in all, with what lies on the ground, waits at the huts and is being carried."* A shortfall's reason follows it. The limit sentences group their numbers (*1,002*, not *1002*), and the clearing's sentence uses the limit's own count, not the stores alone. |
| 2 | A card's Settings fold repeated a status line that contradicted the card's top: *"chapel 1 is working."* under *"No priest — the chapel holds no services"*. | The fold speaks only of the map's idle ring: *"Stopped — the map rings it while its marker is on."* or *"If it stops, the map rings it while its marker is on."* The top line alone says how the work goes. |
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
- *Herder* for *Herdsman* (34): the review said *"if Joe wants it"*; left for him.

## B2 — the windows (to come)
Build queue opening off the screen (5), a list of silenced warnings (6), cards fitting between the strip and the tool bar (22), one
header for every window (15), and Settings' groups (21).

## B3 — the style rules (to come)
Column headings and one word each for *Trade* and *Good* (16), capitals (17, 18), one number and percent formatter (24), the
*"1"* after a building there is only one of (25), the tool bar's categories (20), and the store card's dash for *none* (9).

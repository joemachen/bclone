# The oak UI — the game's look, walnut frames round the paper (art lane; once "the alternate UI", beside the parchment)

> ⭐ **THE OAK IS THE ONLY LOOK (A628, 2026-12-24) — Joe: *"let's remove the parchment UI option from the game and we'll use the oak UI as the only UI."*** The parchment, the Dev panel's switch, `KITH_LOOK` and the slate under them are gone. **What is true now is §3a**; below, *today*, *the parchment*, *both looks*, *worn in the oak* and `KITH_LOOK=oak` tell how it was built, and are kept as the record.

> **Status: 🔨 STEPS 1–2 OF 5 AND HIS NEXT PASS MERGED INTO `main` (A578; A580; A582, 2026-12-22); STEP 3, THE BUILD BAR'S TILES, MERGED TOO (A583; A584); STEPS 4–5, THE ALERT, THE LOG'S RULE AND THE PEOPLE LIST'S FACES, MERGED TOO (A585; A586; A589); HIS SIXTH PASS (A590) AND HIS ANSWERS TO IT BUILT, MERGED INTO `main` AT HIS *"merge it"* (A592); THE TOWN'S SIGN AS HIS FERNHOLLOW BUILT (A593) AND MERGED AT HIS *"Merge the sign"* (A594), PUSHED AT HIS *"Push"* (A595); HIS SEVENTH PASS (A596) AND EIGHTH, HIS PICKS PAINTED (A598), MERGED INTO `main` AT HIS *"then merge and push and proceed"* (A599, `6550d325`) — THE BUILD BAR ON PAPER, THE INITIAL B ON ITS WORDS' LINE, THE PEOPLE HEIGHT REMEMBERED; THE TOWN'S SIGN MOCKED AGAIN, AWAITING HIM (A591); THE PARCHMENT TO BE LEFT IN TIME, HIS WORD — approved, Joe's nine calls answered "All as recommended" (A576).** The inventory and mock
> sheets (A573), repainted closer to the picture (A574), their corners and flourishes after his crops of it (A575). The build (§7):
> step 1, the theme and the Dev panel's switch, is built (A577) and merged into `main` (A578); step 2, the top boards and the year's
> dial, is built (A579) and merged at his *"Yes to both"* (A580); **his next pass on the oak is built (A581) and merged at his *"yes, add it and merge"* (A582):**
> the top bar on one row (compact goods, the dial a bronze medallion, the name in capitals over a ribbon) and People and Professions
> one window with tabs — his call 3 reversed, its one `Main.cs` line in. **Step 3 is built (A583):** the build bar a walnut tray of cream
> tiles, its one `Main.cs` line in, merged (A584). **Step 4 is built (A585):** the alert framed in the oak and the log's lines on a rule, merged (A589) — its
> three `Main.cs` lines in at his *"proceed with your recommended course"* (A588), the picture at the town hall, or the founding site before it stands, at his *"A: the village's heart"* as worded to him (§4 item 12, A587). **Step 5 is built (A586):**
> each villager's face before their name in the People list, in both looks, its two `Main.Roster.cs` lines in at the same words; steps 4 and 5 merged into `main` at his *"Yes, merge"* (A589). Each
> line in a systems-lane file went in as its own commit on `art`, labelled *pending Joe's yes*. Today's parchment look stays the default
> and is untouched by everything here (the probe's `oak look:` and `ui theme:` lines hold it so).
>
> **Joe's words (2026-12-20), verbatim:** *"i also want to queue up an alternate UI, based on the attached inspiration - elements
> should be created in photoshop - and i dont want to abandon the old look immediately, i want to be able to switch between them,
> maybe in the dev control panel? and the attached inspo isn't prescriptive - it was created with nano banana, so we may have to
> make some changes based on our tastes and design decisions."* His go (2026-12-22, relayed by the coordinator): *"proceed with
> both systems and art as planned"* — the alternate UI ahead of the awaiting-paint register (`art-inventory.md §17`).
>
> **The reference:** `joe-ref-alternate-ui-fernhollow.jpg` in the notes folder (`local_ad07a17e…`). **The mocks:** the notes folder
> `local_9fef7d76…/alternate-ui/`, sheets 0–4, and `NOTE-for-joe.md` beside them. Made outside git in `D:\Projects\brushes\altui\`
> (`altui.jsx` paints the parts in Photoshop with the UI's own library, `ui/ps/lib.jsx`; `mock.py` lays them over his Ravenscar at
> rest with the game's painted icons and his fonts).

## 1. What it is, and the rules it keeps

The reference is today's screen, the same windows in the same places, dressed differently: a **wooden moulding round the parchment**
of every window, **boards** across the top, a **dial for the year**, **square wooden buttons**, **tiles** in the build bar, a log with
**coloured filter chips**, and an alert with a **wax seal**, an **illuminated initial** and a **picture**. The mocks keep that and
nothing more: what the game shows is unchanged, only how it is dressed.

- **Legibility first** (`ui-art.md §1`, Non-Negotiable 1): every word stays in Joe's ink on the same parchment, so the contrast
  measured for the parchment look (A113–A117) holds; a warning keeps its colour *and* its mark; nothing is told by colour alone.
- **Everything you see is painted** (A561): every part in §2 is painted in Photoshop (§5). Text stays set in his faces.
- **The two looks are one game.** A look changes what the screen is dressed in and, where §3 says so, where a few things sit. It
  never changes what a window holds, what a button does, or a word.

## 2. The inventory — every element the new look needs

Sizes are logical px at 100 %. *Today* is the parchment look (`ParchmentLook.cs`); *role* is the `UiLook` name it is asked by.

| # | Element | Today | The oak look | Role (`UiLook`) | Painted |
|---|---|---|---|---|---|
| 1 | **Window** (People, Professions, the log, Dev, Stores, Lore, Chronicle, Settings, the trade window, every other) | deckled parchment sheet | a walnut frame, 13 px, square at its corners, a lighter raised lip at the paper; a bronze cap wrapping each corner (stippled, an engraved line, a rivet) | `panel` | ✍️ mocked |
| 2 | **Card** (a building's, a person's), selected and not | parchment sheet, lapis edge when selected | a slimmer moulding (8 px); selected: a lapis bead inside it | `card`, `card_selected` | ⏳ |
| 3 | **A window's head** — title, grip, ▾, × | a row on the sheet | a dark walnut band, the title set on it in cream, the grip and ▾ pale; the × a dark square | `header_band` (new) | ✍️ mocked |
| 4 | **Tabs** (the town hall's, the trade window's, the Chronicle's) | flat parchment buttons | a tab, held / not held | `tab`, `tab_held` (new) | ✍️ mocked |
| 5 | **Buttons** (an alert's answer, a window's actions, the Dev bar) | flat parchment, a lapis swash held | a plaque: normal, under the pointer, held | `Button` styleboxes | ✍️ mocked |
| 6 | **Small buttons** — the speeds, the professions' − and +, close | words | a square of dark walnut, its mark cream; held, a cream face with a lapis bead | `square`, `square_held` (new) | ✍️ mocked |
| 7 | **The top bar** | one long strip (`strip`), wrapping to two lines in a busy village (D877) | four boards, each capped in bronze: the name on a signboard pointed at its ends, carved scrolls at its points and over its top, the date on a plate across its foot; the dial and the speeds on dark wood; the goods; the people and the nomads' seal (§6 call 2). ⭐ **Since A581, on one row:** the name in capitals, larger, the date on a ribbon tucked behind the sign (no scrolls); each good its big icon and figure, no word, the badge on the icon's shoulder, *more ▾* a **+**; the people in columns, the nomads' switch its painted icon, the visitors' chips hung under the board | `sign_body`, `sign_crest`, `sign_ribbon` (was `sign_plate`, A579–A580; ⭐ repainted as his Fernhollow, A593: `altui.jsx`'s `banner_board`, `banner_cartouche`, `banner_ribbon`), `board`, `board_dark` (new; the sign in three parts, A579) | ✅ built (A579; A581; the sign A593) |
| 8 | **The year's dial** | the season's icon in the strip | a round dial, the four seasons washed in its quarters with the game's own painted season icons, an iron hand turned by the day; ⭐ **a medallion since A581:** 92 px, in a bronze ring that stands proud of the board, its seasons washed softer | `dial`, `dial_pointer` (the hand) (new) | ✅ built (A579; A581) |
| 9 | **A good's warning** | ⚠ after the number | a small red wax badge with *!* | `badge` (new) | ✍️ mocked |
| 10 | **The build bar** | one band, small icons over words | ⭐ **on watercolour paper since A591** (his eighth note, his *"looks good! proceed"*): the paper in a walnut frame, its ends square in iron filigree, the crest on top (the sign's design in the same iron since A622); each button its painted icon on the paper, its word under it in ink capitals in the heading face; held, a hollow in the paper with the lapis bead and the word in lapis; new, the rubric word and the parchment's stroke; the dividers rules carved in it — *step 3's, replaced:* a dark walnut tray pointed at its ends, iron straps and curls on them, a carved crest on it; each category and tool a cream tile, its painted icon inside, the word under it in cream on the wood; held: a lapis bead, the word pale lapis; ⭐ **built (A583):** new, the word lit red with the new mark's stroke lit under it; the two dividers grooves cut in the floor; Menu's tile ≡ (it has no picture, D1000); the tray 110 tall, the parchment bar's own | `tray` (`altui.jsx`'s `tray_square_paper` since A591), `crest`, `paper_held`, `paper_rule` (A591; step 3's `tile`, `tile_held`, `tray_groove` gone) | ✅ built (A583; on paper, A591) |
| 11 | **The log's filters** | a dot and a coloured word | chips tinted by their category when on, an outline when off | `chip` (new, pale, tinted in code as the yard things are, A562) | ✍️ mocked |
| 12 | **The log's lines** | coloured words | the same, on a thin rule with a bead at each day stamp | `log_rule`, `log_bead` (new; the bead for the build, A585) | ✅ built (A585) |
| 13 | **An alert** (a moment) | a parchment banner: title, words, the answer | a broader frame capped in bronze, a double rule, leaves inked in its corners; a **wax seal** at its head; the title's first letter in an **initial**; a **picture** (§6 call 5); a **divider**; the answer on a plaque | `alert` (the mocks' `panel`), `seal_*`, `initial`, `divider`, `picture_frame` (new; the frame for the build, A585) | ✅ built (A585) |
| 14 | **Checkbox, dropdown, scrollbar, slider, rule, pill, bar** | painted parchment controls (A106) | kept; the scrollbar's grabber re-painted in oak | as today | ⏳ (grabber only) |
| 15 | **Tooltip and popup** | parchment slip | kept — on the paper slip, by this row (A628) | as today | — |
| 16 | **Title, pause and new-game screens** | parchment | kept in the first build; framed later if he likes the look | as today | — |
| 17 | ~~**The minimap** (*The valley*)~~ | — | — | — | ⛔ removed at Joe's word (D1379, 2026-12-23: *"remove 'the valley' mini map function from the game and from the menu"*) |
| 18 | ~~**The Dev panel's switch**~~ | — | — | — | ⛔ gone with the parchment (A628) |
| 19 | **Small portraits in the People list** (§6 call 4) | none | the villager's painted portrait (A548), 20 px, in a ring | (code) | ✅ built (A586): the close face in its own painted ring |

## 3. How it plugs in — the look seam

The seam exists (`ui-art.md §4`, §9.5, A110): **every skin and colour the interface draws with is asked of `UiLook` by name**, and
`UiLook` answers from the theme the game wears (`UiLook.Wear`, put on by `LookLoader` before any window is built). Today the only
look is `ParchmentLook.Build()`; with no theme, slate.

1. **A second look is a second theme.** `OakLook.Build()` (a new art-lane file, `OakLook.cs`) makes a theme: `ParchmentLook`'s
   colours, fonts and controls (it is the same parchment and ink), with the panel, card, strip, buttons and the new roles of §2 from
   `textures/ui/oak/`. **Rows 1–6, 9, 11, 14** need nothing but the theme: they are roles `UiLook` already asks, or a role added to
   `UiLook` with today's answer as its fallback (so the parchment look is unchanged to the byte — `ui theme:`'s rule).
   ⚠️ **Built (A577): not quite nothing.** A flat button draws no stylebox whatever its theme, and a tint cannot make only the
   window titles cream; so rows 3, 4, 6, 9 and 11 take five one-line seams in `UiLook` — `WindowHead`, `Tab`, `Square`,
   `WarningMark`, `Chip` — each a no-op unless the theme names its part, called at their sites (`Main.cs`, `Main.Chronicle.cs`,
   `Main.RecordsWindow.cs`, `Main.Strip.cs`). The window's head band is its own part (`header_band.png`) drawn by the head, the
   frame (`window_plain.png`) holding no band, so a window of any width takes it.
2. **Which look is worn** is read by `LookLoader` from a small view-side file, `user://look.cfg` (Godot's `ConfigFile`; not the
   sim's `PlayerSettings`, so the suite is not touched). Missing or unreadable: parchment. `KITH_LOOK=slate` still wins, for renders.
3. **The switch** sits in the Dev panel (debug builds only, `hud.md §7`), per Joe's *"maybe in the dev control panel"*: *Look:*
   with the two names, the worn one held. Because windows take their skins when they are built, the switch **writes the file and
   brings the screen back in the other look with the village as it was** — the game saved to a scratch file and loaded, the path
   *Load* already takes (`Main.Saves.cs`, `ReloadCurrentScene`). ⚠️ To be proven in the first build step: the scratch save never
   shows in the load list, and the clock, the camera and the open windows come back where they were.
   ✅ **Proven (A577):** the scratch save is `user://changing-look.save`, outside `user://saves`, deleted once opened; on a copy of
   his Ashbourne save the tick, the pause and the camera's centre and zoom came back across both switches. ⚠️ **Not kept:** the open
   windows (they close, as on any load) and the village log, which is not in a save and starts afresh.
4. **Rows 7, 8, 10, 12, 13 change where things sit**, not only their dress — four boards instead of a strip, a dial, tiles, a picture
   in the alert. Those are asked by layout constants in the theme (`top_boards`, `bar_tiles`, `alert_picture`), each read in one
   place, **0 in the parchment theme, so its layout is today's**.
5. **The probe.** `bar height` stays asserted at **110 for the parchment look** (the default), unchanged. A new line, `oak look:`,
   wears the oak theme for a moment (`UiLook.Use`, as `ui theme:` does) and asserts: every part loaded at its size; the parchment
   theme's answers unchanged; the oak bar's own height, measured and written down when built; the strip, or the boards, ending left
   of the right column at 1280 wide (`hud.md §6`); the switch's file read back.
   ✅ **Built (A577)** as listed in A577's entry; the oak bar measured **110**, the parchment's own, by a probe run wearing the oak
   (`KITH_LOOK=oak`), every line of it green. Until step 2 the strip is the parchment's in both looks.
   ✅ **Step 2 built (A579):** the oak's strip is four boards (rows 7–8) — §7's step 2 says how. The line asks, in the parchment: the
   seven new parts at their masters; `top_boards` and the boards' parts the oak's alone; the strip its four groups on its slip; the
   hand in its season's quarter at every season's first and last day; each quarter's icon its season's, all four painted; the
   name's cream on the sign's wood, every ink on the date's plate and at the boards' paper edges, and STOPPED's lit red on the dark
   wood, all ≥ 4.5 : 1. Worn in the oak (`KITH_LOOK=oak`) it reads the boards themselves: in order, holding the strip's own
   pieces, the name in cream, the hand at today, at most two lines at 1,280 and 1,422 and none wider than the room.
   Its today is read off the date on the plate, not the sum that turns the hand: that sum on both sides scored zero against a
   hand a day on. **Red-checked:** 15 mutants, 14 red; the zero is the look's own test taken off `DressTheTopBoards` in the
   parchment — the parchment has none of the boards' parts, so the parts' test returns there anyway and nothing changes for
   the probe to see. Kept and written down (D326).
   ✅ **The next pass (A581):** the plate is the ribbon (`sign_ribbon`, its inks read the same way); worn in the oak the line
   reads besides the name in capitals at its size, the date on the ribbon, each good compact, **+** on a dark square, the chips
   hung and adding no width, the nomads' icon, and **one row at Joe's size (1,422 at 75 %) for a busy village posed and put
   back**; and the tabs (none in the parchment; in the oak the heads, the held tabs, both-open settling as Professions, the swap
   in place both ways and by the Menu's word). **Red-checked:** 14 mutants, 11 red on the first run; the three zeros — the hung chips (measured with no visitor waiting), the boards' gap (the strip's one-line sum counts its own 14, not the oak's 6: the oak went back to the strip's gap) and the title through a fold (nothing folded it) — each guard tightened and run again: 3 of 3 red (D326).
   ✅ **Step 3 (A583):** in the parchment the line reads `bar_tiles` and the five parts the oak's alone; the tray at its painted height,
   200 master px at 0.55 = the bar's 110, its room and row making 110 too, so its pointed ends are never stretched; the cream, the held
   lapis and the new red on the tray's floor where the words stand, all ≥ 4.5 : 1; and no tile on the parchment's bar. Worn in the oak:
   every bar button a tile — its own drawing unseen, its face first among its children, its picture the button's icon (≡ for Menu, a
   glyph where none is painted) — the two grooves, the tray the skin and 110 tall; each flyout's tile held with its word lapis while
   it is open and no other held, its flyout standing on the tray inside the window at 1,280 and at Joe's 1,422; Works marked new
   reads the lit red with the lit stroke, unmarked cream; its building in hand, held; and the tray, every category earned, no more
   than 55 % of Joe's window (51 %; 14 px beside each word made it 61 % and ran it under his Dev window). **Red-checked:** see A583.
   ✅ **Step 4 (A585):** in the parchment the line reads `alert_picture`, `log_rule` and the nine parts the oak's alone; every ink on
   the alert's paper where words stand ≥ 4.5 : 1 (the foot read at the corners' inner edge: the plaques are centred between the
   leaves), the initial's rubric on its gilt (5.07 : 1); the seals' hues verdigris, ochre, red; the title split at its first letter;
   the head row's corners clear of the leaves, read off the painted frame; and nothing dressed, the log's room the parchment's.
   Worn in the oak: both alerts in the `alert` frame, the head initial-then-title with the title unseen, the picture first under
   it, the divider over plaques centred; a warning's foot between the leaves; each tone its seal, its initial and the rest of its
   title, the picture at the heart (a home posed at the founding and put back), none with no home; the log's 16 px room, its
   rule inside it and its beads one an entry, a line apart, on the rule. **Red-checked:** see A585.
   ✅ **Step 5 (A586), in both looks:** every People row a face slot no wider than the trade icon (read off `UiIcons`, not the face's
   own constant); from none made, one painted in a frame and the rest waiting; then each row its own villager's face; the list rebuilt,
   none painted again; the list shut, none painted; the face round in its ring, made at least twice the side it is drawn at, and the
   family tree's face made smaller (0.045 off it; the whole portrait, round in a ring too, 0.142). **Red-checked:** see A586.

## 3a. As it is now — one look (A628)

- **The files.** `OakLook.cs` the walnut and its parts, `OakLook.Base.cs` what it stands on (the text's roles, the faces, the flyouts'
  and the new valley's paper, pills, bars, tech cards, checkboxes, sliders: `ParchmentLook.cs` until A628), `Inks.cs` the inks and the
  paper, used by the look and by what is drawn by hand. `UiLook` asks the theme by name; `LookLoader`, the autoload, puts it on.
- **A name the look does not have is a fault said out loud:** kept in `UiLook.Missing`, written once to the errors, drawn magenta. There is
  no second look, and no slate, to fall back on.
- **`user://look.cfg`** keeps the dragged heights under `[oak]`. A file that says `[look] worn="parchment"` opens in the oak, its heights
  kept, its line left alone and unread.
- **Rows 1–4 are now true of every window:** the Chronicle, the records, a person's page, the trading post, the region, the carter's and the
  minstrel's stood in a card's frame with a bare title; each has the walnut frame, the dark head (`UiLook.WindowHead`), dark squares for
  its small marks, and the post its tabs.
- ✅ **The last four on torn paper, in the card's frame (A632, Joe's *"Oak card frame"*):** the build bar's flyouts, a tool's options, the
  loading words, the new valley's strip with its veil's words — all `UiLook.SmallBox`, a card's own skin. Tooltips and pop-up lists keep the slip.
- **Every window stops above the build bar**, at every text size (A633; `hud.md §9.7`): the heights he drags (A590, A596) are kept as he
  asked them and drawn no taller than the room. And under the top boards where there is room (A636).
- **Words in the window's frame with no dark head** (the build bar's info card) ask `UiLook.PanelWithNoHead`: the same frame, 24 px at the top.
- **The probe** wears the oak, always. `ui theme:` holds 30 roles and 19 skins to their inks and paintings by hand and asks that nothing was
  missing; `ui contrast:` reads the paper `oak look:` does not (the slip); `oak look:` reads the seven windows, the seams,
  the file and the parts. **Gone with the parchment, nothing left to ask:** its answers unchanged, its undressed seams, bar and strip, its
  two-window People, its lines under `KITH_LOOK=slate`.

⚠️ **Lanes.** Rows 1–6, 9, 11, 14 and the look's file are art-lane files (`OakLook.cs`, `LookLoader.cs`, `textures/`). The switch's
two plaques (row 18) and rows 7, 8, 10, 12, 13, 19 touch the systems lane's `Main.Strip.cs`, `Main.ToolBar.cs`, `Main.Cards.cs`,
`Main.cs` (the moment banner) and the People list — each a small, named seam like A110's, made on `art` only when the systems lane
is not in those files (`ui-art.md §4`'s rule), or handed to the systems lane. The coordinator's to arrange.

## 4. Where the mocks depart from the picture, and why

1. **Joe's fonts, not the picture's.** Metamorphous for titles, Grenze Gotisch for words, Cardo for figures (D879, D883, A120, D881).
   The reference's serif capitals are the generator's; titles stay in sentence case, as today.
2. **A ribbon without scrolls.** The reference hangs a scroll-ended ribbon; Joe: *"i hate the scrolls"* (A114). The name is carved
   on a signboard; the date was on a plate let into it (A579) until his next pass asked for *the date on a ribbon tucked into the
   sign* (A581): a plain band whose ends fold back behind the sign — no scrolls.
3. **The seal's colour follows the answer.** The picture's seal is red on a happy arrival. Red means something is wrong in this
   game (`hud.md §10`), so: verdigris for tidings (*Good*), ochre for a warning (*Heeded*), red for a misfortune (*So be it*).
4. **The warning badge is red, not orange** — rubric is the game's one warning colour (`hud.md §10`), and the badge is a mark with
   *!*, so it is told by its shape too (`ui-art.md §1`, rule 3).
5. **The alert answers in the game's words** (*Good*, *Heeded*, *So be it*, D1223), not the picture's *"Greet him (go on)"* and
   *"See lore"*; the *Tell me no more of this* box stays on a warning.
6. **A log filter that is off is an outline**, not a paler chip: on and off told apart by more than colour.
7. **Held stays lapis.** The picture has no blue; lapis is *held* everywhere in the game (`hud.md §10`), so the held speed and the
   held build tile carry a lapis bead, and the held word on the dark tray is a pale lapis *(on paper since A591: the held hollow's lapis bead, the word in the parchment's lapis)*. *(A573's 7, "slimmer wood", went with
   the repaint (A574): the frames are near the picture's now, 13 px on a window, 11 on a board, 22 on an alert. The strip must still
   never run under the right column (`hud.md §6`), and a window grows by its frame (A113).)*
8. **The grip and ▾ stay** on every window's head — dragging and folding a window are Joe's (D504, A215); the picture has only ×.
9. **~~Two windows, not one~~ — one window with tabs, in the oak (A581).** Call 3 was **A**, two windows (A576); his next pass
   reversed it: *"People and Professions: put this into one window with tabs"*. In the oak both are headed *Population & labour*
   (sentence case, as item 1 keeps every title), a People tab and a Professions tab under the head; one is shown at a time, in the
   other's place; a village opens on Professions (D887). They stay two windows underneath — each its own title in the settings
   file and its own word on the Menu — so saves, settings and the parchment are untouched. The parchment keeps two windows.
10. **20× stays in the Dev bar** (A212); the speeds board holds Pause, 1×, 2×, 4×, 10×, as today.
11. ~~**The minimap stays** (the picture has none).~~ ⛔ The minimap is gone from both looks, removed at Joe's word (D1379, 2026-12-23: *"remove 'the valley' mini map function from the game and from the menu"*).
12. **The alert's picture shows the village's heart, for now (A585).** Call 5 was *"the place itself"*, but a moment carries no
    place: none of the 35 places in the sim that raise one says where it happened. Until it does, the picture is the middle of the
    lived-in homes (`TitleSnapshot.HeartOf`), and with no home there is no picture. ✅ **His call 5, refined** (relayed, A586):
    *"A: the village's heart"* — the heart until a systems slice gives moments their places (HANDOFF's ⏸️ list, open), and the
    picture follows with no art change. ⚠️ The relay glossed it as the town hall, or the founding site before it stands: built as
    offered, the homes' middle, until he says which — one line, `PlaceOfTheAlert`. ✅ **Which (A587):** the town hall — the words he
    answered were *"the picture shows the town hall, or the founding site before the hall stands"*. `OakAlert.PlaceOf`: the hall's
    centre where the map draws it, else the founding site; an alert always has a picture.
13. **The log's day stamp stays at the head of its line** (A585): the mock set it on a line of its own beside the bead; kept
    inline, the log takes no more height in the oak than in the parchment, and the bead sits on the entry's first line.
14. **The initial's letter is a deeper rubric** (A585): the parchment's rubric read 3.89 : 1 on the gilt; `RubricOnGilt`
    `#5e170f` reads 5.07 : 1.

## 5. The mocks (outside git)

`D:\Projects\brushes\altui\`: `altui.jsx` + `run.ps1` (Photoshop 25.9.1 by COM, the UI's `lib.jsx`: Adobe's papers, the brushgen
tips, pen paths; the grain from `chrome.jsx` direction 3's walnut recipe), 24 parts, each a 2× master PNG with its PSD
(`png/`, `psd/`); `mock.py` (PIL) sets them over `review-screens-01-at-rest-2560.jpg` with the game's painted icons, the portraits
of A548 and his fonts. The sheets: **0** today and the oak look; **1** the oak look, whole; **2** the alert three ways, the seals;
**3** the painted parts; **4** the top bar two ways. ⚠️ Where the new pieces are smaller than today's, today's UI is covered with
map borrowed from beside it; the log's lines and the alert's B picture (the reference's own) are mock words and a mock picture.

**The second pass (A574).** Compared side by side with the picture, the first read as today's parchment put in picture frames
where the picture is carved dark wood holding cream panels. Repainted: dark walnut, not orange oak; rounded frames with carved
corner brackets, no brass nails; a window's head a dark band with its title in cream; the build bar a dark tray with iron scrolls
and a crest; dark squares for the speeds and steppers; a signboard for the name; ruled tables; soft shadows; everything about a
quarter smaller; the alert's title on one line; the stray seal off the villagers board. New parts: `panel` (an alert's frame),
`sign`, `tray`, `crest`; the `header` part went into the window. The first pass is kept beside it: `altui-v1.jsx`, `mock-v1.py`,
`png-v1/`.

**The third pass (A575)**, at Joe's crops of the picture's corners (the name sign's end, a window's corner, the build bar's
end): the carved brackets gave way to bronze corner caps, the frames squared with a raised lip at the paper; the sign and the
tray pointed at their ends, the sign carved at its points and over its top, the tray's ends in iron; the speeds on dark wood
(`board_dark`, new); the alert's corners inked with leaves. The second pass is kept: `altui-v2.jsx`, `mock-v2.py`, `png-v2/`.

## 6. Joe's calls (plain words in the note; recommendations first)

**Answered 2026-12-22: *"All as recommended"* (A576).** So: 1 the look as mocked, go on; 2 **A**, four boards; 3 **A**, two
windows *(reversed in the oak at his word: one window with tabs, A581)*; 4 **A**, small portraits in both looks; 5 **A**, the place itself; 6 **A**, the seal by the answer; 7 **A**, today's
painted icons; 8 **A**, the switch in the Dev panel; 9 — no recommendation was offered, so **"Oak"** stays the name, as the Dev
panel's plaque reads in the mocks (his to change at any time).

1. **The look as mocked** — walnut frames, dark head bands, the tray, plaques, squares, tabs, chips, seals: go on / change (the
   wood lighter or darker, the frames thicker or thinner, the carving plainer or richer).
2. **The top bar:** **A** four boards as pictured *(recommended)*; **B** one walnut board, today's strip as it is.
3. **People and Professions:** **A** two windows as today, framed *(recommended)*; **B** one tabbed window as pictured.
4. **Small portraits in the People list:** **A** yes, in both looks, as its own small piece *(recommended)*; **B** not now.
5. **The alert's picture:** **A** the place itself — a framed view of the map where it happened, so it is always true and needs no
   painting *(recommended)*; **B** a painted picture for each kind of moment, about 14 to start and one more for every new kind;
   **C** none — the seal and the initial only.
6. **The seal's colour:** **A** by the answer *(recommended)*; **B** always red, as pictured.
7. **The build bar's icons:** **A** today's painted icons in the tiles *(recommended)*; **B** new, larger icons painted for every
   category and tool, about 12.
8. **The switch:** **A** in the Dev panel, the screen coming back in the other look with the village as it was *(recommended)*;
   **B** in Settings, for everyone.
9. **Its name:** "Oak" is a working name.

## 7. The build (picked, A576; step 1 built and merged, A577–A578)

On `art`, one commit a step, each with its probe line red-checked (D326), all four checks every time:
1. **The theme and the switch** — `OakLook.cs`, `textures/ui/oak/`, `LookLoader` reading `user://look.cfg`, the Dev panel's two
   plaques; rows 1–6, 9, 11, 14 of §2. The `oak look:` probe line. Seen in a window on a copy of one of his saves, both looks.
   ✅ **Built (A577), merged into `main` at his word, the town hall's tabs kept (A578)** — seen on a copy of his Ashbourne save in both looks; 10 mutants, 10 reds.
2. **The top bar's boards and the dial** (rows 7–8), at his call 2.
   ✅ **Built (A579), merged into `main` at his *"Yes to both"* (A580), the two `Main.cs` lines with it.** In the oak, `Main.OakBoards.cs` moves the strip's own pieces onto
   four boards (`OakBoards.cs`): the name in cream on a signboard, the date on its plate; the year's dial (its hand turned to the
   day, the game's season icons in its quarters) and the speeds on dark wood, Pause drawn as two bars; the goods, each its icon
   and figure (the wax badge beside it) over its word; the people, the counts over their breakdown, the nomads' switch beside
   them. **The same nodes, moved** — the strip's code, `Refresh` and the probe's other lines never know the look — and the boards
   are the strip's flow's children, so D877's wrap and D998's tallest hold for them. **Painted:** `sign_body`, `sign_crest`,
   `sign_plate` new (the mocks' sign was one picture of one name; three parts let any name fit), the plate's rim lightened so the
   date reads 4.5 : 1 to its room; `board`, `board_dark`, `dial`, `dial_pointer` as mocked (A575). **Seams** (two lines in
   `Main.cs`, put to Joe): `DressTheTopBoards()` at `BuildTopBars`' end; `MoreColumns` four in the oak — the taller boards left
   *more ▾* 647 px tall in 580 of room at 150 % on an 800-high window (the oak run's `groups:`), 500 with four columns.
   ⚠️ **Two lines in a busy village, as the strip is** (D877): on his Ashbourne at his size the boards need 2,072 px on one line
   of 1,526 (the parchment's strip 2,244), Ravenscar 1,758; the second line, the people's board, is 62 px tall where the
   parchment's is 27, so a window he has placed under today's strip sits over it until moved (the default places clear it).
   ⭐ **His next pass (A581, merged at his *"yes, add it and merge"*, A582)** — his words: *"People and Professions: put this into one window with
   tabs"*, *"do 1-4 (top bar)"*, *"keep our body type (Grenze Gotisch)"*, *"keep our village log's filter chips at the bottom"*.
   **One row:** his Ashbourne's boards 1,481 of 1,526 at his size (2,072 at A579), Ravenscar 1,442; the probe poses a busy village
   (every good at *88,888*, 199 villagers, a blight year, a band waiting) and holds it at 1,506 ≤ 1,526. Bought by: each good its
   26 px icon and figure, its word hidden (still the cell's, for its tooltip and `Refresh`), the badge on the icon's shoulder;
   *more ▾* a dark square **+**; the people's counts in columns, each over its partner, the passing counts a fourth column; the
   nomads' switch its tick and the painted nomads, its words in its tooltip; the visitors' chips hung under the people's board
   (`OakHang`), adding nothing to the row; the boards' room 14 and 15 at the sides, the gap between them the strip's own (14, which its one-line sum counts). **The dial** a
   medallion: 92 px, its slot 52 wide so it stands over the board's edge, a bronze ring with a deep shadow, 8 beads and a lip, the
   seasons washed at 78 % and blurred. **The sign:** the name at 26 in capitals; the date on `sign_ribbon`, a band whose ends fold
   back 26 px behind the sign, its inks 4.66 : 1. **The sun after 10×** is the day-and-night view's switch (A249), not weather — it
   does not repeat the dial, so it is kept. **People and Professions:** `Main.OakTabs.cs` (§4 item 9); a tab, or a Menu word,
   shows its window where the other stood (by its offsets, so a fold still shrinks it) and puts the other away; both remembered
   open settle as Professions. **Seam:** one line in `Main.cs`, `DressThePeopleTabs();` after `BuildTheWindowsColumn();`, in at his word (A582).
   **Probe:** the `oak look:` line's step-2 part reads the ribbon, the capitals, the compact cells, the +, the hung chips, the
   icon and the busy row; a new part reads the tabs (none in the parchment; in the oak the heads, the held tabs, the settle and the
   swap both ways and by the Menu's word).
3. **The build bar's tiles** (row 10), at his call 7.
   ✅ **Built (A583), merged into `main` at his *"Merge it"*, its one `Main.cs` line in at his *"Add it, looks right"* (A584).** In the oak, `Main.OakTray.cs` dresses the
   bar's own buttons (`OakTray.cs`): the panel's skin the tray (`tray`, nine-sliced across its floor, its ironed ends fixed, drawn at
   its painted height — 110, the parchment bar's, so every flyout, the info card, the tool options and every window placed above the
   bar stand where they did); the crest drawn on its top's middle, standing 26 px over it; each button a tile, drawn by its face —
   `tile` or `tile_held`, warmer under the pointer; the painted icon at 30 px in it (the strip's 20); the word under it in cream; held
   (its flyout open, or the hand holding its building or tool) the lapis bead and the word `#b9c8ee`; new (D880) the word in the
   wood's lit red (`Ember`, STOPPED's on the speeds) with the parchment's own painted stroke tinted to it under the word — its rubric
   unseen on the wood; the two dividers `tray_groove` (painted new, the mock's two drawn lines). **The same buttons, dressed:** each
   is drawn unseen (`SelfModulate` clear) under its face, so the hand's tint and the new mark's red and stroke, which the bar's code
   puts on it every relight, never land as ink on the wood; the face reads that state each time the button redraws. ⚠️ **Its own
   words laid out at a pixel:** unseen at their size over their icon they stood a button 70 tall in the row's 66 (78 with the new
   mark's stroke) and the bar 114 and 122; the face sets them at the size they had. The `ui icons:` line's 20 px icon stays the
   button's own (an `icon_max_width` of 1 tried first turned it red). **Width:** at his size the tray is 721 logical px (the
   parchment's bar 586; 870 with 14 px beside each word at first, which ran its right end under his Dev window — 5, the mock's).
   **Seam:** one line in `Main.cs`, `DressTheBuildBar();` after `BuildControlPanel();`. *(The tiles replaced by paper at A591, step 6: the
   seam the same.)*
4. **The alert** (row 13), at his calls 5 and 6; the log's rule (row 12).
   ✅ **Built (A585), merged into `main` at his *"Yes, merge"* (A589); its three `Main.cs` lines in at his *"proceed with your recommended course"* (A588).** In the oak, `Main.OakAlert.cs`
   dresses both alerts — the passing banner and the window that waits (`OakAlert.cs`): the frame `alert`, its corners (bronze caps,
   leaves inside a double rule) never stretched; the seal standing over its head by the answer (call 6); the title's first letter in a
   gilt initial, the rest of the title drawn by its face over the label, unseen; the picture first under the head — a second, paused
   `VillageMap` in a SubViewport borrowing the live map's ground, as the title screen's snapshot does, framed in `picture_frame`, at
   the town hall, or the founding site before it stands (§4 item 12, A587); the divider over the answers, centred on plaques. The log's own label takes 16 px at its
   left and a rule drawn behind its words, a bead at each entry's first line. **The same nodes, dressed:** the moment's code and the
   log's markup never know the look. **Seams:** three lines in `Main.cs` — `DressTheAlertsAndTheLog();` after
   `BuildThePassingPanel();`; `DressTheAlert(panel, moment);` after `ShowThePassingMark(passing);` and after
   `ShowTheParagraphs(moment);`.
5. **The portraits in the People list** (row 19), at his call 4 — both looks.
   ✅ **Built (A586), merged into `main` at his *"Yes, merge"* (A589); its two `Main.Roster.cs` lines their own commit, in at the same words (A588).** `Main.RosterFaces.cs`
   puts the villager's close face (A548, in its own painted ring) in the name column's icon at the trade icon's 20 px, made at 48
   (`VillagerPortraits.ListFaceOf`). A face takes 10–16 ms, so a row shows a blank of its size until its face is made and the list
   paints one a frame while it is open, in its order; 400 kept apart from the cards' and trees' faces, so the list rebuilt each tick
   paints nothing again. **Seams:** `FaceTheRosterRow(item, row.Id, world);` in `RebuildTheRoster`; `PaintTheRosterFaces();` at
   `RefreshRoster`'s end.
6. **His sixth pass** (A590, from his play-test at `d07502a5`) — built on `art`, not merged. In the oak: the log's chips
   at `ChipRoom` (9 a side), every one of a `CheckBox`'s eight icons blanked (it keeps room for the widest, the radio's too); the
   alert's initial closed up (`InitialGap` 0, its letter 30 — **A**; **B** a 46 box and a 40 letter, for him to pick) and its head
   a grip (`MakeDraggable`); the build queue `DefaultPanelWidth` wide, a site on two lines; People and Professions one height
   (`HoldThePeopleHeight`), either window's bottom corners dragging both (`LetTheCornersSize`, `OakCornerGrab` 24, a 96 px floor),
   for the session; the dial's ring ending at its slot (`DialCentreX` 18), the row's 6 the air before the pause; the five speed
   squares one width (`OakSpeed`). **Systems lines, pending his yes:** `Main.BuildQueue.cs`, and two in `Main.cs`. **Mocked, not in
   (A561):** the build bar on watercolour paper at his eighth note, replacing step 3's tray of tiles — the frame's ends square in
   iron filigree, the icons straight on the paper, ink capitals, carved rules, held a hollow and the lapis bead — and the town's sign
   as his concept's: board, gilt border and brackets, cartouche, a ribbon with V-cut tails (`altui.jsx`: `tray_square`,
   `tray_square_paper`, `paper_rule`, `paper_held`, `banner_board`, `banner_cartouche`, `banner_ribbon`; `png-p6/`). The probe:
   `Main.OakPassSix.cs`, in `oak look:`.
   ✅ **His answers (A591):** *"1. B, but have the baseline at the same place for the bottom of the letter and the rest of the
   sentence so it is all level 2. looks good! proceed ... 4. yes 5. yes 6. yes"*, then *"we're going to abandon the parchment look
   eventually, so dont worry about doing #6, actually"*. **Built:** the initial B (`InitialSide` 46, its letter 40), the words drawn on
   the letter's line (`OakTitleFace.Baseline`); the bar on paper (`OakBarFace`: the icon at 36 on the paper, the word in the heading
   face's capitals at 11, *Storage & trade* on two lines; held `paper_held`, five-sliced so the bead stays round, faint and beadless
   under the pointer; the parchment's inks and stroke; `tray.png` the painted `tray_square_paper`, `paper_rule` between the groups);
   the People height kept between games in the oak's `look.cfg` (`[oak] people_height`, written at a corner drag's release; the
   look's write keeps it). The drag and the narrow queue stay the oak's. **Mocked again, not in:** the town's sign closer to his
   Fernhollow — the long hexagon, a double brass moulding, an openwork band hugging each slanted end, an acanthus on top, painted
   wood, a mottled ribbon sized to its date (`banner_*` repainted; round one kept as `altui-p6a.jsx`, `png-p6a/`).
   ✅ **Merged at his *"merge it and build the sign with the dot"* (`2db260c9`, A592); the sign built (A593):** its three parts the
   mock's (`sign_body` ← `banner_board`, ends fixed 230 master px; `sign_crest` ← `banner_cartouche`; `sign_ribbon` ← `banner_ribbon`,
   fixed 130), laid out as the mock (the name at the board's y 92, 92 px from each edge; the band's middle on y 183); the name gilt in
   Cardo made bolder with a dark edge and a shadow, at 26 (the mock's 28 ran the busy row past his window); the date drawn dotted
   (`OakDateFace`, *Day 15 • Spring, Year 77*) over the clock's own label, unseen; in his Grenze — his *"Keep Grenze"* (A593).
7. **His seventh pass** (A596, from his play-test at `e825cea6`) — built on `art`, not merged. In the oak: the speeds' board on
   paper (`board`; `board_dark` and `OakLook.Ember` gone), STOPPED in the paper's rubric — the town's sign the one board on wood;
   the pause screen's sheet the window's walnut frame (`pause_sheet` ← `window_plain`, `OakLook.PauseRoom`); a window's title
   under the pointer `head_hover`, `OakLook.LapisOnBand` (#b9c8ee), read by `UiLook.WindowHead` where a look names it, folded or
   open; the alert's head row indented `OakAlert.HeadIndent` (14) in a `MarginContainer`, clear of the corner vine's curl (master
   x 60–84, y 135–157), the initial still the row's first; the village log, build queue, stores and buildings each dragged taller or
   shorter by a bottom corner (`Main.OakHeights.cs`, `LetTheCornersSize` shared with People's; a 60 px floor), each height kept in
   `look.cfg` `[oak] log_height`, `queue_height`, `stores_height`, `buildings_height` (`LookLoader.ReadHeight`/`WriteHeight`).
   **Systems lines, pending his yes, their own commit:** the queue's fit (`Main.BuildQueue.cs`) and the stores' (`Main.cs`) ask
   `OakListHeight` first. **Mocked, not in (A561; `altui.jsx`, `png-p7/`):** the bar's centrepiece in iron (`crest_iron`, `crest_iron_wood`);
   the held build button four ways (`held_shade`, `held_wash`, `held_ring`, `held_ribbon`); thinner strokes (`plaque_thin`,
   `plaque_ink`, `card_thin`, `card_ink`); the divider as a countdown, outside in to its sprig, closing the alert, with an *Alerts
   close by themselves* setting on by default. The probe: `Main.OakPassSeven.cs` and `TheListsSize`, in `oak look:`.
   ✅ **The countdown, built at his answers (A597):** held while paused, full while the pointer is on the alert, real time at every
   speed. `OakCountdown` on each dressed alert steps `OakAlert.CountDown` (14 s, the banner's own) and presses the first answer at
   the line's end; `OakCentred.Left` draws the line left (`OakAlert.Spans`, the sprig never eaten) over a 25 % trace; the banner's
   own fade kept a minute ahead while its line runs. The tick `alerts_close`, on, the oak's alone. **Systems lines, pending his yes:**
   its `PlayerTicks` row (`Main.Settings.cs`) and `AddTheAlertsCloseTick(body);` (`Main.cs`).
8. **His eighth pass** (A598, his answers to pass 7 at `5fe25f37`): both pending commits his; a window dragged taller lengthens its
   paper (`PaintedPatch.Lengthens`: its middle laid again, every other band turned over, never stretched); the countdown blind to the
   pointer (held only while paused) *(overturned by Joe, D1393: the line is full while the pointer is on the alert and starts again from
   full when it leaves, as pass 7 built it)*; his picks painted in `altui.jsx` — `crest` the smith's iron (340 × 112, `CrestRise` 46), `paper_held`
   the lapis bookmark (`HollowRise` 9), the plaques' edge one line of ink, the cards' walnut at 7. The probe: `Main.OakPassEight.cs`. Merged (`6550d325`, A599).
9. **The tabs and the held squares** (A604, his *"yes, thinner on those too"*) — built on `art`, not merged: the thinner walnut of
   pass 8 on `tab`, `tab_held` (the rim 7 → 3.5 master px) and `square_held` (6 → 3, the bead kept); sizes, margins and rooms as they
   were. The unheld `square` is solid walnut, no rim to thin: as it was, his to call. The probe: `Main.OakPassEight.cs`.
10. **His ninth pass, Hollowmere's notes** (A622, 2026-12-24) — merged and pushed (`ee2913b7`, A625): the professions' − and + on the bare paper
   (`UiLook.Stepper`, `OakStepper`: no skin, the square's room to click, ink; the rubric under the pointer, lapis pressed, faint off);
   the sign's name lower (`NameY` 92 → 98) and its date higher (`RibbonRoom` 11, 23 → 9, 25); the speeds' words up 3 px (`SpeedOver` 1,
   `SpeedUnder` 7), the pause's bars and the goods' *+* with them; the log's filters in to the line of beads (`AlignTheFilters`, `OakAlert.RuleX`).
   **The build bar's crest** is the sign's design in the bar's own wrought iron, a painting of its own (`crest.png`, 260 × 72, the cartouche's script in
   the corners' iron; `CrestScale` 0.5, `CrestRise` 20.5; pass 8's is gone). **The held button's ribbon** is his **C**: beside the icon (`bar_ribbon.png`,
   silk 11 × 25 px, `RibbonGap` 2 off the icon's edge), over the pale wash (`paper_held.png`, no ribbon in it now); a button is at least 64 px wide
   (`NarrowestButton`) so that the silk is always on its own button, nearer its own icon than anything else. The probe: `Main.OakPassNine.cs`, `Main.OakTray.cs`.

11. **The only look** (A628) — built on `art`, not merged: §3a.

**A606 — a text box's hint.** *Find a name* and the other empty boxes' hints are the muted ink at 80 % (`ParchmentLook.FieldHint`), 4.87 : 1 on the field where a typed word is 12.87; the theme had set none, so Godot's near-white showed (1.05 : 1). The oak only, until **A612** (Joe: *"Fix both"*): both looks now, set in the parchment's theme the oak is built on; and the ✕ that clears a box, near-white too, in ink (6.19 : 1), lapis held (4.38). **A614** (Joe: *"Make it dark"*): selected words in ink on the selection's tan, 8.71 : 1, where Godot's white was 1.83. The probe's `oak look:` holds both looks to it.

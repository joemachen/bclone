# Spec: The title and pause screens — a door in, and a door out

**Decisions:** D353 (the shell's order: error boundary → per-stage seeds → new-game screen → settings
persistence → save/load → **title and pause**), D477/D479 (the new-game screen — `new-game-screen.md`), D504
(settings persistence — the probe never touches the player's files), D507–D510 (save/load — `save-load.md`:
*Continue* and *Load…* on the new-game screen *"until the title screen exists"*, *Save* in Settings *"until the
pause screen exists"*), D364 (the error boundary — a stopped village is not saved), **D516 (Joe's calls for this
screen, 2026-10-05 — §2)**.
**Status:** ✅ **BUILT (D517), PLAYED (2026-10-06), THE SAVE ROW FIXED (D518), MERGED TO `main` AND PUSHED (D519).** 🔨 **D706 (2026-11-07): the speed keys 1–5 and the bar's focus rule (§5.1, §8.3)
— ✅ played, merged and pushed (D710, Joe: *"merge and push and commit in the most logical order"*; it read *"on `claude/distracted-cori-b8df71`, unmerged, unplayed"* until D744).** View only; nothing in
`Kith.Sim` changed and no golden moved. Probe `title:` and `pause:` green, **9 mutants, 10 reds, no zeros** — `pause:` read
❌ from D567 to D584 because the probe left a moment up, fixed in the pose (D585, §8). 🔨 **D805 (2026-11-20, on
`slice/morale`): the pause screen's hitch — the save list is read when *Load…* opens, and only each save's head
(§5.2); built, unplayed, the merge at Joe's word.** ✅ **Merged into `main` with W2 at his word (D810); ⏸️ still unplayed — his eyes on it are HANDOFF's ⏸️ item and his Phase 6 QA walk's (`phase-6-qa-checklist.md`).** *(Read "the merge at Joe's word" until D1220, Phase 6's gate.)* ⚠️ What
the probe cannot press (§8): *Continue* and the backdrop from a real save, *Quit to title*, a pause-screen *Load…*,
*Quit to desktop* — they wait for §10.5. Owner: Joe + Claude Code.

---

## 1. Why this exists

The shell's last two doors. Today the game opens straight onto *A new valley*, with *Continue* and *Load…*
tucked under its *Found* button; and once a village is running there is no way out of it but the window's ✕,
and *Save* lives in Settings beside the share-out tick. Save/load put both there **until these screens exist**
(`save-load.md §8`, §11.3) — this slice moves them where they belong and adds the two exits a game is expected
to have: back to the title, and to the desktop.

## 2. Joe's calls (D516, asked before the spec)

1. **The name on the title screen: "Kith" for now** — the codename, as Godot's window title already says.
   One string in one place, so the day it has a name it changes once.
2. **Behind the title: your latest valley** — the valley of the newest save that opens, painted by the game's
   own `ValleyTexture` (the new-game preview's painter); a fresh random valley when there are no saves.
3. **The pause screen holds all four**: *Resume* · *Save* (moved from Settings) · *Load…* (the title's list;
   loading another village autosaves this one first) · *Settings* · *Quit to title* (autosaves first) · *Quit to
   desktop* (autosaves first).

## 3. The title screen (`TitleScreen.cs`)

> ⭐ **Repainted by the art lane (A180, `title-screen-art.md`), Joe's brief:** the dimmed band below is now a parchment panel
> docked left; with no save *Continue* and *Load…* are **hidden**, not disabled; *New village* or *Continue* is the one red
> button; a **Settings** item between *Load…* and *Quit* holds the player's own settings (`title-screen-art.md §2a`). The
> rules below — what each item opens, the refusal — are unchanged. ⚠️ **The backdrop below is not:** since A190 it is one village in
> the four seasons, a committed picture (`title-screen-art.md §4b`); the title no longer reads a save to draw itself.

What the game opens on. ⭐ **Its rules are Main's and the sim's; the screen only lays them out** — the
new-game screen's shape (`NewGameScreen`, which raises events and Main acts on them).

- **The backdrop**: the newest save that opens, opened with `SaveFile.Open` (14–31 ms, `save-load.md §3`) and
  baked whole by `ValleyTexture.BakeAfresh` — the real valley, with its clearings, fields and worn paths — then
  the opened loop is dropped. ⛔ **Continue does not reuse that loop**: a village comes in from disk by one door
  (`Main.OpenTheVillage`), and a second door is how the two come to differ. No saves (or the newest refused):
  a valley from a rolled seed, the new-game screen's own dice. Under the probe there are never saves
  (`save-load.md §9`), so the probe always sees the rolled valley.
- **The words, over a dimmed band on the left**: **Kith** large; the build under it small (`v0.0.1` — the
  same `BuildVersion` the save list shows).
- **The buttons, in this order:**
  - **Continue** — opens the newest save that opens. Its tooltip names it: *"Ashford — Autumn, Year 12 ·
    autosave1"* (the load list's line). With none: disabled, tooltip *"No saved village yet."*
  - **New village** — the new-game screen (§4).
  - **Load…** — the popup that sits on the new-game screen today, moved here unchanged (every save, newest
    first, a refused one greyed with its refusal as the tooltip). Disabled when there are no saves.
  - **Quit** — closes the game. Nothing to save: no village is open.
- **A refused save says so here**: *Continue* or *Load…* on a save that will not open leaves the title up with
  the refusal sentence under the buttons (`save-load.md §7`'s words — never a half-loaded village).

## 4. The new-game screen

- **Loses *Continue* and *Load…*** (they are the title's now) — `BuildTheSaves` goes, with its `Saves`
  property and `LoadAsked` event.
- **Gains *Back***, left of *Default settings*: to the title. Nothing is founded; the rows the player moved are
  not remembered (they are remembered when a village is founded, D504 — unchanged).

## 5. The pause screen (`PauseScreen.cs`, inside Main)

- **Esc opens it** when there is nothing nearer to close: a tool in hand goes down first, then *What's here*
  closes (D327, D390 — unchanged), and only then does Esc pause. ⛔ A moment panel still takes Esc to dismiss
  itself (its branch returns before the switch). **Esc or *Resume* closes it.**
- **It stops the village while it is up**: the speed it found is kept and given back on *Resume* — so a player
  at 4× comes back to 4×, and one who had paused with Space comes back paused. While it is up the keyboard does
  nothing else (no speed keys, no Tab, no B) and the map takes no clicks — the screen is a full-window dim with
  a centred panel that stops the mouse.
- **The panel, top to bottom:**
  - **Paused** (heading), and *"{village} — {Day N, Season, Year N}"* under it.
  - **Resume**.
  - **Save**: the name box and *Save* button, as they were in Settings (an empty name saves as `year-N`), with
    the caption *"It also saves itself every spring and when you quit — the last 3 are kept."* The result is
    said **on the pause screen, under the Save row** (D518 — green for a save, the warning colour for a refusal) and
    in the village log after resuming. Enter in the name box saves too, and the *Load…* list below refills at once.
    ⛔ It used to be "said in the village log as today" — it never was: that line went to the audit file only.
  - **Load…** — the title's popup. Picking a save: this village is autosaved (*"before loading another"*), then
    the chosen one opens — see §6 for why that order needs care.
  - **Settings** — closes the pause screen and opens the Settings window. ⚠️ **The village stays paused** (the
    kept speed is not given back), because the player went to Settings, not back to the village; Space or a
    speed key resumes as always (§5.1).
  - **Quit to title** — autosaves (*"on quit to title"*), then the title screen.
  - **Quit to desktop** — autosaves (*"on quit"*), then closes the game.
- **On a village stopped by an error** (`_halted`): *Save* is refused in the log exactly as today; the two
  quits go without saving — `Autosave` already returns on a halted village — and their tooltip says so:
  *"The village stopped on an error and will not be saved — the last autosave is from Year N."*
- **Settings loses its Save row** and its caption. The share-out tick stays where it is.

### 5.1 The speed keys, and why no bar button may keep focus (D706, 2026-11-07)

- **The keys:** Space toggles paused ↔ 1×; **1 = 1×, 2 = 2×, 3 = 4×, 4 = 10×, 5 = 20×** (Joe: *"i want to add keybinds to the speed changes: 1x = 1, 2x = 2, 4x = 3, 10x = 4, 20x = 5"* — 1–4 existed,
  5 was the one missing; the 20× button has been on the bar since 2026-08-29). The hint under the bar reads *"space to
  pause · 1-5 speed · …"*. While the pause screen is up all five do nothing (§5; the `pause:` line presses 4 and 5).
- **Space is a press, not a hold** (Joe: *"space for pause should be pressed, not held = or offer that option in the settings menu"*). ⛔ **It always was a toggle in the handler** — `_UnhandledKeyInput`
  filters `Pressed: true, Echo: false` and flips paused ↔ 1×. What made it read as "held" was a **focus leak**: a Godot
  `Button` defaults to `FocusMode.All`, so the speed button the player last *clicked* kept keyboard focus; Godot maps
  Space to `ui_accept`; and a focused `BaseButton` fires `Pressed` on the key's **release**. The press reached the handler
  and paused the village; the release re-pressed *1x*. **The rule: every button on the control bar — speed, skip, Centre
  on village, Settings, Records, Tree, the tabs, the filters, Cancel, the brush's shape and the whole strip — refuses
  keyboard focus.** `RefuseKeyboardFocus` sweeps the bar once after it is built, and the `space:` probe line (§8) faults
  any `BaseButton` under it that takes focus, so a later button cannot leak quietly. **No settings option**: the cause is
  a leak, not a preference, and the option Joe offered would have been a switch for a bug. `LineEdit` and `SpinBox` keep
  focus as before (the rename box, the stock limits) — the WASD poll already yields to a focused `LineEdit` (D379).

### 5.2 The save list is read when *Load…* opens, never when the pause screen does (D805, 2026-11-20)

- **Why.** Joe, 2026-11-20: *"there is a hitch for a few seconds after pausing and then the villagers kind of pop
  in"*. His log had two frames of **831 and 885 ms** (`other 828.1 · gc0 136, gc2 62`), each straight after a burst of
  one `format N, where this build reads 13` line per old save. `OpenThePause` built *Load…*'s rows on the spot, and
  every row was `SaveFile.ReadHeader`, which gunzipped and parsed **the whole save, the village included**, to read
  six fields at its top. He has **439 saves in 163 village folders (7.7 MB)**; read that way they take **1.8–2.0 s**
  on this machine with hundreds of collections (a copy, measured 2026-11-20). Space-pause never hitched — it opens
  nothing. The villagers "pop in" because the frame froze, not because of how they walk.
- **Two changes; either alone would have done, and each covers what the other leaves:**
  1. **The pause screen reads no save to open.** *Load…* reads the list each time its popup is about to open
     (`MenuButton.AboutToPopup`), so it is always today's and **D518's refill after a save goes**: the next open
     reads afresh. With no save on disk the popup holds one greyed row, *"No saved village yet."* (the title's
     *Continue* tooltip), where the button used to be disabled — it cannot know there are none without looking.
  2. **`SaveFile.ReadHeader` reads the head of the file only** (`save-load.md §8`): the first 4 KB inflated, the
     top-level members up to `"world"`. On Joe's 439: **40 ms against 1.8 s**, and every one of them reaches
     `"world"` inside its first 16 KB, old formats included. A head that does not reach `"world"` (a header grown
     past 4 KB, members in another order) or will not read is **read whole, as before**, so every refusal the list
     shows is today's. The title keeps its list read up front — it needs the newest save for *Continue* and the
     backdrop — and gets the cheap read.
- ⚠️ **The one thing the head read changes:** a save whose JSON breaks **after** its header (cut short, garbage in
  the village) is listed as openable, and refused in words when it is picked, its `.bad` copy kept — `Open`'s
  refusal, one click later. The list never kept a `.bad` copy; it only greyed the row. (A save that parses but holds
  a wrong value in its village — a key missing, a wrong type — was listed as openable before D805 too: the list
  never read past the header's six fields.)
- **The probe** (`pause:`, §8): opening the pause screen reads no save list; *Load…*'s popup about to open reads it
  once; and under the probe, which lists nothing, the popup holds the greyed row.

## 6. Leaving a village — the scene is reloaded, never torn down

⭐ **Quit to title and Load… from the pause screen both reload the scene** (`GetTree().ReloadCurrentScene()`),
and the fresh `Main` opens on the title — or straight into the chosen save. Main builds its UI once, from
`StartTheVillage`, and nothing anywhere takes it down; a teardown would be a second path through every panel,
cache and signal in 23,000 lines of view, written to be wrong once. A reload cannot leak the old village into
the new one. Checked before choosing it: **the view has no mutable statics** (only `static readonly` colours
and one style box), and `_ExitTree` already disposes the audit log.

- **What crosses the reload** is one static, `Main.OpenOnStart` — the path of a save to open, or null. Set just
  before the reload; read and cleared by `_Ready`. A refused open there shows the title with the refusal (§3).
- ⛔⛔ **THE AUTOSAVES ROTATE BY RENAMING** (`SaveFile.WriteAutosave`: `autosave1` → `2` → `3`, the oldest
  deleted). So *"autosave this village, then open the save the player picked"*, done in that order, opens the
  wrong file when the pick is one of this village's own autosaves — and **a deleted one** when it was the
  oldest. **The chosen file is copied aside first** (`user://saves/.opening` + the extension), then this village
  is autosaved, then the copy is opened by the one door and deleted; the village log names the file the player
  chose, not the copy.
- **Quit to desktop** autosaves and calls `GetTree().Quit()` — which does **not** raise
  `NotificationWMCloseRequest`, so the autosave is explicit, never left to the ✕'s handler.
- The window's ✕: autosave on quit, from a running village only. ⭐ **Since A236 Godot's own answer to it is off
  (`AutoAcceptQuit`)**, because the village's picture takes a few frames: a village saves, is pictured, then closes (0.15 s);
  anywhere else, or at a second ✕, it closes at once. *Quit to title*, *Quit to desktop* and *Load…* wait the same way.
  *Load…* and F7 say *"Painting Ravenscar…"* first, the village picked by its name (A239, A608).

## 7. The words

| Where | Words |
|---|---|
| Title | **Kith** · `v0.0.1` · **Continue** · **New village** · **Load…** · **Quit** |
| Continue, none | *No saved village yet.* |
| New-game screen | **Back** |
| Pause | **Paused** · *{village} — {Day N, Season, Year N}* · **Resume** · **Save** · **Load…** · **Settings** · **Quit to title** · **Quit to desktop** |
| Hint under the bar (D706) | *space to pause · 1-5 speed · WASD pan · wheel zoom · r turn · tab routes · home recentre · c fold panels · h hide them* |
| Pause, halted | *The village stopped on an error and will not be saved — the last autosave is from Year N.* |
| Under Save (D518) | *Saved as test.* · *Saved as test, replacing the earlier save of that name.* · *Nothing is saved while the probe runs.* · the halted refusal · *The village could not be saved (…). The last save still stands.* |
| Audit log | *Autosaved (on quit to title) to …* · *Autosaved (before loading another) to …* |

## 8. Verification

Nothing in the sim moves, so the suite and every golden must be byte-identical; the guards are the probe's.
Two new lines, each red-checked (D326) by breaking the thing it claims and counting the ❌:

1. **`title:`** — the probe now meets the title first. ✅ when: the backdrop has a valley on it; *Continue* is
   disabled (the probe has no saves) and *New village* is enabled; the words column ends inside the window. Then
   the probe presses *New village* and the `new game:` line runs as it always has.
2. **`pause:`** — on the running village: Esc with nothing in hand opens the pause screen and the driver reads
   paused; Esc again closes it and gives back the speed it found (posed at 4×); Settings has no Save row; the
   pause screen has one. It never presses Save, Load or a quit (the probe never touches the player's saves, and
   a quit would end the probe).
3. **`space:`** (D706) — three clauses on the running village, after `pause:`. **The rule:** no `BaseButton` under the
   control bar takes keyboard focus (named if one does). **The key:** 5 reads 20×. **The symptom, reproduced headless:**
   a synthetic left click on *1x* through `Viewport.PushInput` (press and release at the button's centre), then a Space
   press and release pushed the same way — the village must be paused after the press, still paused after the release,
   and nothing may hold focus afterwards. ⚠️ If the click does not reach *1x* the line says so in words (*"a synthetic
   click … did not reach 1x headless — the release path is Joe's hand check"*) rather than claiming the release was
   tested. **It did reach it** (2026-11-07): the line reads *"clicked 1x, Space's press paused, its release left it
   paused"*.
- `bar height` stays **151**, `tile centres`, `new game:` and `save:` stay ✅, and `done.` prints.
- **Red-checked (D706)** — each mutant's landing confirmed by one exact match before its probe ran:

  | Mutant | Broke | Read |
  |---|---|---|
  | M1 | the focus sweep never runs (every bar button at Godot's default) | `space:` ❌ 3 reds: 62 bar buttons take keyboard focus (every one named, *Pause* to *Unmark*); *Space's release resumed the village at 1x — the clicked button fired on ui_accept's release*; *Button "1x" holds keyboard focus after the click* |
  | M2 | *Settings* given `FocusMode.All` back after the sweep | `space:` ❌ 1 red: *1 bar button(s) take keyboard focus: "Settings"* |
  | M3 | the `Key5` case removed | `space:` ❌ 1 red: *5 set 1x, not 20x* |

  **3 mutants, 5 reds, no zeros.** ⭐ **M1 is Joe's symptom reproduced headless, word for word**: with the sweep gone, the synthetic click left *1x* holding focus, Space's press paused and its release resumed the village at 1× — the probe saw the leak before the fix and its absence after.
- **Red-checked (D517)** — each mutant's landing confirmed by a single exact match before its probe ran:

  | Mutant | Broke | Read |
  |---|---|---|
  | T1 | the backdrop never set | `title:` ❌ no valley |
  | T2 | *Continue* always enabled | `title:` ❌ offered with no save |
  | T3 | the band 3000 px wide | `title:` ❌ ends at 3000 of 1280 |
  | P1 | Esc's third step removed | `pause:` ❌ did not open |
  | P2 | the village not stopped | `pause:` ❌ runs at 4× **and** a speed key reached it (2 reds) |
  | P3 | the keyboard gate only for Esc | `pause:` ❌ a speed key reached the village |
  | P4 | *Resume* gives back 0× | `pause:` ❌ gave back 0× |
  | P5 | the Save row back in Settings | `pause:` ❌ Settings still has Save |
  | P6 | no Save row on the pause screen | `pause:` ❌ no Save |

  | M1 (D518) | the line under Save never shown | `pause:` ❌ Save said nothing |
  | M2 (D518) | the Load… list not refilled after a save | ⚠️ **zero** — the probe writes no save, so it has nothing to list; Joe's replay is the check |

  **11 mutants, 11 reds, one zero (M2, written down).** ⚠️ The ways out (*Quit to title*, *Load…* through the copy aside, *Quit to
  desktop*) and *Continue* are not probed: a probe that pressed them would end itself or touch the player's saves.
- ⛔ **D585 — `pause:` read ❌ from D567 to D584, and the game was right.** The probe's late `Refresh` shows any waiting
  moment the twelve-year run raised; from D567 the probe's own valley empties and is re-founded, and *"Four nomads
  have found the empty valley"* was up (twice queued) when the line pressed Esc. Esc dismissed it — the nearer
  meaning, as `_UnhandledKeyInput` orders it — and the pause never came. **The pose now lets every waiting moment go
  by first, then poses its own and guards the order a moment and the pause share:** a moment takes Esc and the pause does not come; then
  nothing in hand and *What's here* closed, Esc pauses. A fault names what was open (`WhatIsOpen`).

  | Mutant | Broke | Read |
  |---|---|---|
  | E1 (D585) | the run's moments not let go by | `pause:` ❌ the posed moment did not show (a moment was up: "Four nomads …") |
  | E2 (D585) | a moment no longer takes Esc | `pause:` ❌ did not dismiss it; paused over a moment (2 reds) |
  | E3 (D585) | Esc's pause arm emptied | `pause:` ❌ did not open (nothing was open) |

  **3 mutants, 3 reds, no zeros.**
- **Joe plays it** (§10).

## 9. Not in this slice

- **A full settings screen** (D508) — the autosave cadence and whatever else gathers there. *Settings* on the
  pause screen opens today's window.
- **Ironman mode** (D507) — its name is Joe's.
- **A real name and a title treatment** — *"Kith" for now*.
- **Deleting or renaming saves** from the list.

## 10. Order of work, and what Joe looks at

1. This spec, D516 in §7, §6's line — committed first.
2. `TitleScreen.cs`; `_Ready` opens it; the new-game screen's saves move to it and it gains *Back*; the
   `title:` probe line.
3. `PauseScreen.cs`; Esc's third step; the Save row moves; *Quit to title*, *Quit to desktop*, *Load…* through
   `OpenOnStart` and the copy aside; the `pause:` probe line.
4. The four verification lines (CLAUDE.md); goldens by `git diff`; this status line true.
5. **Joe plays** (`run.bat` on the branch):
   1. Launch: the title over the valley of his newest save; *Continue*'s tooltip names it. *Continue* opens it.
   2. In the village, Esc (nothing in hand) pauses it under the dim; Esc again resumes at the speed he had.
   3. Save under a name from the pause screen; *Load…* an autosave of the **same** village — it opens the one he
      picked (§6's copy aside), and the log says *"Autosaved (before loading another)"*.
   4. *Quit to title*: back at the title, and *Continue* now names the autosave just written. *New village* →
      *Back* returns to the title.
   5. *Quit to desktop*, relaunch: *Continue* opens where he left.

# Spec: The build cards — the paintings on the bar, and the card beside the flyout (systems lane)

> **Status: ✅ §3.4 (D1097): the card holds its words and stands still — built on `slice/play-notes-1206`, merged into `main` at Joe's word (`be28a095`, *"Played it - merge"*)** *(read "not merged" until D1220, Phase 6's gate)*. **✅ BUILT, PLAYED AND MERGED INTO `main` at Joe's word (D974, *"approved. merge."*); claimed D970, built D971, his 32 sentences D972, his play note fixed D973. Pushed at his word (D975, *"Push main"*).** *(Read "unplayed, unmerged" until D974, "Not pushed" until D975.)* Joe: *"write the cards
> in as the next systems slice once the fever slice merges"*. The design is his pick in `build-cards-art.md §1` (version **A**,
> *"A, docked beside"*); this is the wiring. The cards, the info card, the held check, the `description` field and the probe
> line are in; `BuildCardTests` 15 green. ✅ **Every one of the 37 has its sentence**: the five Food ones his from the mock
> (*"the paintings and sentences are fine as drafted"*), the other 32 his at D972 (*"Yes, as drafted"*). ✅ Played; merged at his
> word.
> - **Neighbours:** `build-cards-art.md` (the paintings, the art lane's), `hud.md §8` (the bar and its flyouts — a flyout is its
>   own floater, one at a time, never on hover), `buildings-catalog.md §3` (the row), `building-placement.md` (the refusals).
> - **Brief:** `D:\Projects\brushes\build-cards\systems-brief.md`. Mock: `D:\Projects\brushes\build-cards\build_cards_pick.jpg`.

---

## 1. Goal, and the pillar it serves

A building on the bar says what it is **before** the player puts it down: what it costs, where it may stand and what it does.
Today the flyout is a row of icons over their names, and the only way to learn that a fishing hut needs water is to be refused.
**§1.1, legibility**: the rule is read off the screen before it bites, and while the building is in hand the card says which of
its own rules the spot under the cursor breaks — in the sim's own refusal sentence, so the card and the refusal cannot disagree.

**Not** a tooltip essay, **not** advice. Joe had the distance warning taken out (2026-09-02: *"a warning that fires on most of
the map is not a warning, it is a status bar"*); a card that nags *"best placed near homes"* would bring it back by another door.
A soft line is a **fact with a number** — *"Serves homes within 12 tiles' walk"* — and a building with no reach has none.

## 2. What the player sees

### 2.1 The flyout's cards (`build-cards-art.md §1`)
- Each **building** in a category's flyout is a card **72 × 108 logical**: its name on top, its painting **66 × 84** below.
  Removal's and Harvest's tools stay buttons; Paint land and Move stay on the bar.
- The **Homes** flyout's *Build homes as* choices (cabin, cottage, manor) are cards too — the house, the stone cottage and the
  insulated manor are three of the 37 paintings. They stay choices (lit while chosen), not tools.
- The painting is `textures/ui/cards/<name>.png`, found by the row's own name as the icons are (`UiIcons.Slug`, A111).
- **Fallback:** a row with no painting shows its painted icon on a plain wash of the cards' paper (`#e9d6ae`, A341's flattening
  colour); a row with no icon either shows its code glyph on the wash. A modder's building is never blank.
- **The owed medallion** is drawn over the card's painting, bottom right, gold leaf (`#c4983e`, `ui-assets.md §1.4`), while a
  gift waits — wherever today's code calls `UiIcons.MarkOwed` on that building's button. The ★ in the name stays (§1.1: a
  mark you can read, not only see).
- Everything today's buttons do, the cards do: lit while held (toggle mode), gold and the swash while new (D880), hidden until
  earned, a pick closes the flyout (§8.2).
- The open flyout stands **140 logical** on one row of cards — the card's 108 and the band's margins (measured, D971; the mock
  drew 136, 13 % of Joe's 1080; it was 111). **`bar height` stays 110**: the flyout is not the bar.
- **The name must fit.** Set smaller than the body text (the card is narrow), and stepped down for a long name until it fits the
  painting's width, never below a floor — the probe reports the smallest it used.

### 2.2 The info card — docked beside the flyout (version A)
- **Shown** while the pointer is over a building's card in the open flyout; **kept** while that building is in hand (a pick
  closes the flyout, so the card stands alone then). Nothing in hand and nothing hovered: hidden. A flyout never opens on hover.
- **Docked:** to the right of the open flyout, its foot on the bar's top; where that would leave the window or meet another
  floater, to its left; with no flyout open (a building in hand), above the building's category button the same way.
- **Width 236 logical**, text only (A: no second painting). Its lines, top to bottom:
  1. **The name and its icon**, in the header face.
  2. **The cost** — each good's icon and amount (*25 logs · 9 stone*); per tile for a bridge (*8 logs a tile*), per edge for a
     pasture fence; *Free* for a row that costs nothing (the stockpile, the builder's hut); and while a gift is owed for this
     building (`AFreeLibraryIsOwed`, the smithy's, the great library's, the small cemetery's, the town hall's) *Free — the
     village has gathered the timber and stone*, in the owed gold.
  3. **The rules**, hard first, each on its own line with its mark: ◆ a hard rule (refused if broken), ○ a soft fact.
  4. **One sentence**, the row's `description` (§3), in the body face. A row without one shows none.
- **While held**, each hard rule is checked against where the building would stand under the cursor, at the angle in hand.
  A rule the spot breaks turns **rubric red** (`UiLook.Refused`), its mark becomes ✕, and the sim's own refusal sentence is put
  under it, red. Off the map, or with nothing to check, the rules read plain.

### 2.3 The rules (from the row and the config — never a list of kinds)

| Line | When | Words (numbers from data) | Hard |
|---|---|---|---|
| Must touch | `must_touch` | *Must stand against water* | ◆ |
| Must be near | `must_be_near` | *Must stand within 4 tiles of stone* / *of an iron seam* | ◆ |
| Hunts | `hunting_radius` > 0 | *Needs woods within 12 tiles* | ◆ |
| Only one | `singleton` | *Only one in the village* | ◆ |
| Gathers | `gathering_radius` > 0 | *Gathers within 8 tiles* | ○ |
| Serves | the tavern's trade (`tavern_reach_tiles`) | *Serves homes within 12 tiles' walk* | ○ |
| Lends | a library that lends (`library_reach_tiles`) | *Lends paper to homes within 12 tiles' walk* | ○ |
| Water | `draws_water` (`home_well_reach_tiles`) | *Homes within 12 tiles draw water here* | ○ |

- **Steep ground is left off**: it applies to every building, so on a card it is noise (the brief). So are the impossibilities
  every building shares (under water, something stands there, no route).
- **The literacy gate is left off**: it is an unlock, and the library's card is not on the bar until the village can write.
- The refusal for a hard rule is **the same method `CanBuildAt` returns it from** (§3.2), so the red sentence on the card is the
  one the log would say on a click — by construction, not by copying.

## 3. Data model

### 3.1 `BuildingRow.Description` — `"description"` in a `buildings` row
- One plain sentence a player reads: what the building does. **Content, not state: never hashed, never saved** (the catalogue is
  neither). Empty means none, and the card shows no sentence.
- Beside `Name` in the built-in rows (`SimConfig.DefaultBuildings`); a modder's row states its own.
- ⛔ **No numbers in a shipped sentence** (a number in prose goes false when the data changes) — a guard reads every shipped row.
  A modder is not held to it.

### 3.2 The card, in the sim — `SimWorld.BuildCards.cs`
D966's lesson: *put a sentence a player reads in the sim where a guard can read it too.*
- `BuildCard BuildCardOf(BuildingKind kind)` → `Name`, `Cost` (the row's materials), `CostEach` (*"a tile"*, *"an edge"* or
  null), `Gift` (a gift is owed for this kind now), `Rules` (a list of `BuildCardRule { Rule, Hard, Text }`), `Description`.
- `string? WhyThisRuleRefuses(BuildingKind kind, CardRule rule, Point where, Angle facing)` → the refusal sentence if this one
  rule is broken there, else null. Asks only that rule; a hut across the river is not *"nowhere near water"*.
- **`CanBuildAt` is refactored to call the same four refusal methods** (`TouchRefusal`, `NearRefusal` — today's
  `WhyNotNearItsGround` —, `HuntingRefusal`, `SingletonRefusal`). No behaviour moves; no golden moves.
- **The gift is asked by the same predicates `Mark` spends it by** — each `if (AFree…IsOwed && …)` in `Mark` becomes a named
  predicate (`TheLibraryGiftCovers(kind)` …) that both read.

### 3.3 The view
- `Main.BuildCards.cs` (new): the card button, the fallback wash, the medallion (`BuildCardFace`), the info card floater, its
  placing, the held check, and the probe line.
- The card **is the strip's existing `Button`**, laid out differently (the name above, the painting as the button's own icon
  below, expanded to the painting's box): every place that lights, tints, renames, hides or marks that button keeps working.
- **The held check is recomputed only when what it asks changes** — the kind, the point where it would stand, or the facing
  (CLAUDE.md's rule) — and only while a building is in hand.

### 3.4 ✅ The card holds its words and stands still (D1097, Joe 2026-12-06: *"the menu panel copy still jumps around"*)

- **The cost row is laid out when the card is filled**, at the card's inside width — a new flow container's minimum height is 0 until
  its first sort (D973's trap, on the flyout's row), so the card was placed a row short and its last line hung under the parchment for
  that frame (his well: *"round it."*).
- **Asked each tick, filled only when it says something else** — `WhatTheCardSays` (the name, the gift, the cost, the rules and what
  broke, the sentence) against the last; the tick refilled it from new labels, so at speed nearly every frame was a first frame.
- The probe's `build cards:` line hovers every card on the bar and asks each card's first frame against its laid-out height, and every
  label for every line; then a tick with the same words keeps the same labels. 2 mutants, 2 red.

## 4. Edge cases and failure modes
- **A long name** (*Woodcutter's hut*, *Small cemetery ★*): stepped down to fit; the probe fails a name that does not fit at the
  floor.
- **Opening a flyout after a narrower one** (D973, Joe: *"it initially opens above and then corrects"*): the row is laid out at
  its new width before the flyout is placed, so it stands in its place on its first frame; `flyouts:` reads that first frame.
- **The flyout wraps** at a narrow window: two rows of cards, the info card still docked on the bar.
- **A building in hand with no flyout**: the card docks over its category's button.
- **The windows' column and the right column**: the info card must meet neither (`hud overlap:` holds with it open).
- **A bridge in hand**: it has no hard rule on the card (its refusals are the drag's own, `CanBridgeAt`); the card shows its
  cost a tile and its sentence.
- **Old saves**: nothing saved changes. **Mods**: a row without `description` loads as before.

## 5. Tests and checks
- **Sim (TDD), `BuildCardTests`:** every bar building in the shipped config has its card with the row's own cost; the bridge's
  cost is per tile; the stockpile's is free; a gift owed reads free and goes back when spent; the fishing hut's, the trading
  post's, the quarry's, the mine's, the lodge's, the hall's and the great library's hard rules are there, the others have none;
  the forager's, the herbalist's, the tavern's, the library's and the well's soft lines carry their number from the config and
  change with it; **no soft line is advice** (no *best*, *should*, *near*, *try*); **each hard rule's refusal on the card is
  `CanBuildAt`'s word for word** where that rule is the one broken (a fishing hut in a meadow, a lodge with no tree in reach, a
  quarry far from rock, a second town hall); a rule not broken there reads null; every shipped description is one sentence with
  no digit; the five Food sentences are Joe's words exactly.
- **The probe, `build cards:`** — every building on the bar is a card 72 × 108 with its painting, or the fallback; each painting
  is 264 × 336 and imports with mipmaps; every name fits; the info card shows on a card's hover, keeps while held, hides with
  neither, is 236 wide, docks on the bar's top beside the flyout inside the window, turns a broken rule red with the sim's sentence
  (a fishing hut held over a meadow). Red-checked, the reds counted (D326). **`bar height` stays 110; `hud overlap:` holds with
  the info card open.**
- **All four checks** (CLAUDE.md): the description is a sim and data change, so the suite runs.
- **Red-checked (D971):** the sim's guards 11 mutants, 13 reds; the probe 6 mutants, 8 reds — **two first scored zero**, and each
  found a hole now closed: the card's size was asked against the class's own constant (a card made 74 wide passed; the
  spec's 72 × 108 is typed into the check now), and the hover was posed by hand (cutting the card's `MouseEntered` passed; the
  probe sends the pointer's signals now). And the measuring found a third: a headless probe read the flyout **24 px tall** and
  the info card a third of its height, because a wrapping row's minimum is the one its last layout found —
  `SettleForTheProbe` lays them out first, so `hud overlap:` and `flyouts:` ask the real sizes (the flyout 140, the tallest
  card 211).

## 6. ✅ Joe's call — the 32 sentences (answered D972, *"Yes, as drafted"*)
The five Food sentences are his. The other 32 were drafted (one plain sentence each, no numbers, true to the sim today, each
claim traced to the code — five first drafts corrected), put to him as one list, and taken as drafted; they are in
`SimConfig.DefaultBuildings` beside each name. `BuildCardTests.EveryBuildingOnTheBarHasItsSentence` holds all 37.

## 7. Definition of Done
1. This spec current, its status line true.
2. `BuildCardTests` green; the determinism test green; no golden moved.
3. The cards, the info card and the held check working in the game; the probe's `build cards:` ✅, red-checked; `bar height`
   110; `hud overlap:` ✅ with the card open.
4. ✅ Joe's yes on the 32 sentences, and the sentences in (D972).
5. `DESIGN.md §6`, §7 and HANDOFF updated; the merge at his word.

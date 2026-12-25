# Spec: Lore's lanes — one lane per trunk, techniques as chips, one band at the foot

> ⭐ **Since A628 the oak is the only look:** where this names `ParchmentLook.cs`, read `OakLook.Base.cs` (the styles) and `Inks.cs` (the inks); there is no slate behind it, and no `KITH_LOOK`.

**Decisions:** D976 (claimed; Joe, 2026-11-28: *"Yes, after the cards"*). Amends `tech-tree-map.md §3.6`, `§5` and `§6` (the
panel's shape and its probe); the rules of the map (`§3.1–§3.5`: nodes as rows, the three states, the sim's own numbers, the
introduction) are unchanged. Neighbours: `tech-tree.md §9` (the ten trunks), D440 / D443 (the map), D815 (*Lore* is the
player's word). Brief `D:\Projects\brushes\lore-panel\brief.md`; Joe's concept `concept.jpg` beside it (the idea only).
**Status:** ✅ **BUILT (D979), red-checked; played, MERGED INTO `main` AND PUSHED AT JOE'S WORD (D980, *"merge and push"*, `163d3a4f`).**
*(Read "⏸️ UNPLAYED, UNMERGED" until D980.)*
✅ **Joe's three calls answered (D978, *"Yes, all three"*): empty trunks hidden; the draft's trunks with the tavern in Ground; a
floor of 80 %.** *(Read "✍️ SPECCED AND MOCKED, NOT BUILT; three calls Joe's" until D978, "🔨 BEING BUILT" until D979.)* Owner:
Joe + Claude Code.

---

## 1. Why

Joe, 2026-11-28: *"The Lore panel needs a layout overhaul. Right now it's too tall for the screen: every node carries its
full description, so the list runs off the bottom."* Measured: 21 techniques as 176 × 160 cards in columns by depth, a row
of its own for every technique with no prerequisite (13 of 21) — about 2,600 px. **The cause is the row count, not only the
sentences.**

His asks, and what he cares about (word for word in the brief): one horizontal lane per trunk, left to right by
prerequisite; compact chips (name, state, progress where relevant); the full sentence and progress in one shared area for
whichever chip is hovered; the four states told apart at a glance **and not by colour alone**. The whole panel fits on
screen without scrolling, every trunk present, and keeps fitting as techniques are added; legibility first; **no change to
the art style** (the same parchment, cards, font and connectors); read-only.

## 2. Pillars, and what it must not become

- **§1.1 legible:** a chip says its state by its shape; the band says it in words, the sim's own numbers (`tech-tree-map.md
  §3.3`) — never a percentage.
- **§2.7:** nothing is clicked to unlock. A chip has a hover, never a press.
- ⛔ **Nothing new in the sim's state, nothing hashed, nothing per frame.** The trunk is config; the four looks, the lanes, the
  *learned with* groups and the band's default are derived when the panel is built — on opening and once a season while
  open (`tech-tree-map.md §5`). A hover changes only the band. Fitting is asked on opening and when the screen or the UI
  dial changes.

## 3. The rules

### 3.1 A trunk on each node — data

- `tech_trunks`: rows `{ id, name }` — `TechTree.DefaultTrunks()` unless a config gives its own list (the `tech_nodes`
  shape). **The list's order is the lanes' order, top to bottom**: `tech-tree.md §9`'s — Ground, Woods, Herd, Fire and
  materials, Keeping, Building and ground works, Bodies, Knowing, Cloth and hide, Gathering-in.
- `tech_nodes[].trunk`: a trunk's id, **set on a chain's first node**; a node without one follows its first parent's
  (`TechTree.TrunkOf`). A node may set its own to sit in a lane other than its parent's.
- **Validated at load:** trunk ids unique and non-blank; every node's trunk (its own or inherited) names a trunk; a node with
  no parent and no trunk is refused in words.
- The 21 built-in nodes' trunks: **Joe's call 2 (§7), settled: the draft, with the tavern in Ground** — 13 chain-starting
  nodes carry a `trunk`; the mason, the manor, the mine, the great library, the school, the stone bridge, the brewery and the
  tavern follow their first parent.

### 3.2 Four looks from three states — the view's, derived

`TechTree.StateOf` keeps its three states. The chip's look splits *in sight* by its bar:

| Look | When | The chip | Its shape cue |
|---|---|---|---|
| **Known** | `Known` | the lit card (`tech-card-known`), the name in the known ink | **a tick** at the foot-right |
| **In progress** | `InSight`, progress above nought, not a horizon node | the plain card (`tech-card-locked`) | **a bar** under the name |
| **Not yet known** | `InSight` with nothing done yet, or a horizon node (`not_yet`) | the plain card, faded | **nothing** under the name |
| **Not yet seen** | `Fogged` | the grey card (`tech-card-fogged`), faded | **a "?"** in place of the name |

⭐ **Since D1210 (`paving.md §11.5`), a node on a technique (`knows_technique`, *Cobbled roads*) says who holds it:** known
and written, its tick in the known ink; known only in people, **its tick in the warning ink** (`UiLook.Warned`); lost, the
look of any node not known, the band naming who it went with. **The first nodes that can go back** — *Gravel roads* too,
with its quarry — so the look is read each time it is asked, never latched.

The three painted cards are the ones made for the 176 × 160 card (`ParchmentLook`, `PaintedPatch` corners 12 px): **mocked
at the chip's 150 × 40 they hold the name with room, so no new frames are asked of the art lane.**

### 3.3 Lanes

- **One lane per trunk that has a technique in it** (Joe's call 1, D978: an empty trunk is hidden), in `tech_trunks` order. The trunk's
  name in a left column (136 wide, the header face, wrapping to two lines: *"Building and / ground works"*); a faint rule
  between lanes.
- **In a lane, left to right by prerequisite.** A chain is a node with no parent in its own lane and what hangs from it in
  the lane. Chains sit side by side in data order on **one grid of columns shared by every lane** (150 + 26), so the
  columns line up down the panel. A node's first child sits beside it; a second child takes the next row down (the
  library → the great library, the school), and **the lane grows a row only there.** A lane is as tall as its rows or its
  name, whichever is taller.
- **A chain that hangs from another lane's node** comes after the lane's own chains, at least one column right of its
  parent, so the tree still reads left to right; its line runs down the gap left of it. *Today only the tavern can do this
  (call 2).*
- Lines: the painted connector's ink (`tree_edge`), 2 px, from a parent's right edge to its child's left; a branch steps
  down the gap between the columns.

### 3.4 Learned together

**Derived, never typed: two nodes with the same condition are learned at the same moment** (`StateOf` reads only the
condition), so the mark can never disagree with the sim. Today: the mill and the bakery (`WheatReaped`); barley, the brewery
and the tavern (`ForageGathered`). Every such chip carries **a small pair of rings** at its top-right; side by side in a row
with no line between them (the mill and the bakery) they get **a bracket underneath**; the band names the others
(*"…Learned with the bakery."*). A line already says *this comes from that*; the bracket says *at the same moment*.

### 3.5 The band, and fitting the screen

- **The band** is a strip across the panel's foot, **96 tall, fixed** — the lanes never take it and it never moves. It
  shows the hovered chip: its name (the header face), its sentence, its bar and the gate's number in words
  (*"3 of 5 generations · 45 of 45 people."*), and *learned with* if it is. A chip not yet seen says only that.
- **With nothing hovered it shows the technique closest to being learned** — of those in progress, the fullest bar
  (progress ÷ its number; the data's order breaks a tie), named *"Closest: …"*; with none in progress, the first not yet
  known; with neither, a line saying nothing is in sight yet. The chip the band is about is ringed in the selection ink.
- **Fitting.** The room is **the screen above the tool bar** (under the top boards where its chips can still be read there, else over them — A636, `hud.md §9.7`), less the
  window's own chrome (title and caption), in the panel's units at the UI dial's scale. When the panel at the dial's size
  is wider or taller than the room, it is drawn smaller **down to the legibility floor, 80 % (Joe's call 3, D978)** and no
  further.
  Never a scroll bar, never a trimmed name. **Lore opens wholly on screen** — moved in from where the player left it if it
  would hang off an edge (the mock found Joe's saved spot, x 460, hanging it off the right at the worst case).
- **The worst case** is the window at 1280 × 800 with the dial at 150 % (drawn at 1.125): the room is 1078 × 489.

**One entry has a picture** (A541, on `art`): the minstrel's, at the band's right, once they have come (`minstrels-and-bonfire.md §5.2`). The band keeps its height.

### 3.6 Measured on the mock (scratch, nothing in git; Ravenscar, Year 43, and Elderwood, Year 6)

| | the panel at the dial's size | Joe's usual (1920 × 1080, 100 %) | the worst case (1280 × 800, 150 %) |
|---|---|---|---|
| The tavern in Gathering-in (call 2 as drafted) | 826 × 508 | room 1823 × 832 — whole | drawn at **96 %** |
| The tavern in Ground (recommended) | 826 × 556 | whole | drawn at **88 %** |
| …and the three empty trunks shown as "?" (call 1's alternative) | about 826 × 706 | whole | would need **69 %** |

Each further lane costs about 50 in height: at the worst case today's tree has room for **one more lane above an 80 %
floor, none above 85 %.**

## 4. Data

`tech_trunks` (§3.1) and `trunk` on the 14 chain-starting nodes. The config is not hashed, so no golden moves; the suite
runs because `TechTree.cs` changes.

## 5. Failure modes designed against

- **The mock's own faults (Joe's list):** two trunks mashed into one lane — every trunk its own lane, by data; the info card
  crowding the last lane — the band is outside the lanes at a fixed height; missing connectors — every `requires` is a
  line, including one across lanes; uneven lanes — one row height and one column grid for every lane.
- **Colour alone:** each look has its own shape (tick, bar, nothing, "?").
- **A per-frame rebuild:** built on opening and once a season; a hover only rewrites the band's text.
- **A tree that outgrows the floor:** the probe poses the fullest tree at the worst case and fails by name, so the session
  that adds the technique sees it before Joe does.
- **A line across lanes read as joining two others** (seen in the mock: the tavern's line down from Barley met the smithy's
  and the wooden bridge's connectors and read as one): why call 2 recommends the tavern in Ground, and why a crossing line
  runs down the gap left of its child.

## 6. How it is tested

- `TechTreeTests` (sim): every built-in node resolves to a trunk; a node without a trunk follows its first parent; the load
  refuses an unknown trunk, a repeated trunk id, and a root with no trunk; nodes with one condition are reported together
  (the mill and the bakery; barley, the brewery and the tavern).
- **Probe `tech tree:` rewritten** (replacing D443's 176 × 160 card and 640-wide window): the fullest tree posed (every node
  in progress, one short) at the worst case — every trunk with a technique has its lane; every chip is in a lane; it fits
  the room at or above the floor; the band never overlaps a lane; no label trims; the band holds the longest sentence.
- Red-checked, and the reds counted (D326).

**Built, and red-checked (D979).** Four sim guards, new: `EveryTechniqueSitsInATrunk`, `ANodeFollowsItsFirstParentsTrunk`,
`ABrokenTrunkIsRefusedAtLoad`, `TechniquesWithOneConditionAreLearnedTogether`; `ABrokenTreeIsRefusedAtLoad` passes the trunks.
**6 sim mutants, 6 red:** `TrunkOf` not following a parent (8 of the 10 tech-tree tests — the shipped tree no longer loads);
the unknown-trunk refusal off (1); the no-trunk refusal off (1 — the test asserts its own words, so the other refusal cannot
stand in for it); the horizon learned together (1); a node learned with itself (1); the tavern put back in Gathering-in (1).
**Probe `tech tree:`, 7 mutants, 7 red:** the empty trunks shown (*"lanes … herd … keeping … bodies …"* — and at the worst
screen it would need 708 tall at 80 %: *"past the floor"*, the call's own reason, measured); the band raised 30 into the last
lane (*"overlaps the gathering lane"*); the band 70 tall (*"needs 85 for quarry"*); the chips 30 tall (*"needs 150×39"*); the
labels let trim (31); a floor of 90 % (*"needs … at 90 %"*); every chip 20 low (outside its lane). **Green:** 21 chips in 7
lanes, 826 × 558; on 1280 × 800 drawn whole at the dial's 100 % (room 1634 × 832) and at 88 % at its 150 % (room 1078 × 489);
the chips need 40 of 40; the band 85 of 96 (the quarry's), below every lane. **Rendered on his saves with the real build:**
Ravenscar whole at 1920 × 1080 / 100 %, at 88 % at 1280 × 800 / 150 %, wholly on screen from his saved spot; Elderwood's "?"
chips without the rings, and *"Not yet seen"* in the band on one hovered.

## 7. Joe's calls — ✅ all three as recommended (D978, *"Yes, all three"*)

**Settled: hidden; B (the tavern in Ground, under the brewery — it follows barley, so it needs no `trunk` of its own); 80 %.**
*(As put to him, kept for the reasoning:)*

1. **Empty trunks** (Herd, Keeping and Bodies have no technique today). ⭐ **Recommended: hidden until the data puts a
   technique in one** — three empty lanes are about a third more height and say nothing, and shown they would not fit the
   worst screen above any floor offered (69 %). *Alternative:* each shows one grey "?" chip.
2. **Each technique's trunk.** The coordinator's draft, with one change recommended:

   | Trunk | Techniques |
   |---|---|
   | Ground | the mill and the bakery (learned together) · barley → the brewery, ⭐ **and the tavern** |
   | Woods | the workshop |
   | Fire and materials | the quarry → the mason's yard · the smithy → the iron mine |
   | Building and ground works | the stone cottage → the insulated manor · the wooden bridge → the stone bridge |
   | Knowing | the library → the school, the great library |
   | Cloth and hide | the tailor's shop |
   | Gathering-in | the town hall · the market stall · the cemetery (· the tavern, as drafted) |

   ⭐ **Recommended: B, the tavern in Ground under the brewery.** It comes with barley, so it reads as one story there, and no
   line crosses a lane. *Alternative A (as drafted, §9's own trunk):* the tavern in Gathering-in, its line down from barley
   across three lanes, where it meets two other connectors. *Noted, not recommended to change:* §9 files the quarry and
   the mason under Building and the town hall under Knowing; the draft keeps the lanes even.
3. **The legibility floor** — how small Lore may shrink when the tree outgrows the screen, as a share of the size the UI dial
   draws. ⭐ **Recommended: 80 %** — room for one more lane at the worst case. *Alternatives:* 85 % (no room for another
   lane there today) or 75 %.

## 8. Definition of Done

1. This spec current; `tech-tree-map.md §3.6/§5/§6` point here.
2. Sim guards green and red-checked; the probe green and red-checked; all four checks.
3. Joe plays it (`.\run.bat`): Lore on his save at his size, and with the dial at its biggest; hover a chip; the band.
4. DESIGN §6/§7, HANDOFF. Merge and push at his word.

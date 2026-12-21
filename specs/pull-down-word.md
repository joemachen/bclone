# Spec: the word before pulling down an orchard or a farm

> ⭐ **Extended by the holding pen (`holding-pen.md §5.5`, D1344, on `slice/holding-pen`, unmerged):** a barn or a pen whose beasts
> some have nowhere to go asks too — *"Its 12 sheep have room for only 10 — 2 will wander off the valley. Build a pen first to keep
> them."* — and none is asked when every beast has room somewhere. Asked first, before the farm's question.
>
> Status: **⭐ BUILT (D1240) AND MERGED INTO `main` (`e9267b24`, D1244), PUSHED.** Joe's three calls answered as recommended, in this session
> (2026-12-15), to the words and the three choices put to him (§1). ⏸️ Merging is his word.
>
> Neighbours: `orchards-bees.md §9` (*"the orchard pulled down"* — the open item this closes), `sub-tile-zones.md §3.1` and
> D350 (a farm's ground un-ploughed when the farm goes), `bridges.md §5.3a` (the rebuild's question, D1197 — the box this
> reuses), `move-revamp.md §2.2` (the move's question, D947 — where the box began).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

---

## 0. Why

Joe, 2026-12-15, typed in the coordinator's session: *"pulling down an orchard: needs a warning - so do fields."* Since D350 a
farm's ground goes back to grass when the farm comes down — the plough run backwards (`SimWorld.AfterTakingGround`) — and since
7C (D1236) an orchard is a farmer's workplace, so pulling one down grubs up every tree on its ground. One click on *Demolish*
loses twenty years of trees, or a summer's standing crop, with no word before. The brush already says what each stroke took
(*"3 apple trees grubbed up at Orchard 1 — planted in Year 26."*, *"18 tiles of standing crop were given up with the ground"*);
the click said nothing at all.

## 1. Joe's calls — ✅ all three as recommended

1. **The words** — ✅ these, counts and years read from the game:
   - an orchard: *"Pull down Orchard 1?"* — *"Its 24 apple trees are grubbed up with it, planted in Year 26 and bearing since
     Year 46. New trees take 20 years to bear."*
   - a farm with a crop in the ground: *"Pull down Farm 2?"* — *"Its field goes back to grass with it: 18 tiles of wheat
     standing, not yet reaped."*
   - a farm ploughed but bare: *"Its field goes back to grass with it: 22 ploughed tiles."*
   - answers *Pull it down* (Enter) and *Keep it* (Esc, right-click, a click on the map).
2. **When** — ✅ **only when something is lost**: an orchard with any tree planted, a farm with any ploughed, sown or ripe
   ground. A bare one comes down unasked, as a fresh stone bridge is built unasked (D1197 call 3): a box every time is the
   babysitting §1.2 refuses.
3. **Which acts** — ✅ **Demolish only.** The brush takes ground a tile at a time under the cursor and says after each stroke
   what it took; a box mid-stroke would stop every stroke.

## 2. The shape

- **The sim says what is lost** (`SimWorld.WhatPullingDownLoses(GridPos)`, `SimWorld.PullDown.cs`) — a sentence about ground the
  sim's state can change belongs to the sim (D1096). It walks the farm's held ground once, as `SayTheTrees` does, counting
  what `AfterTakingGround` would take: fruit trees by fruit (the earliest planting year, the earliest year one bears), standing
  crop by crop (`Sown`, `Ripe`), and ploughed `Field`. **Null** — and so no question — when nothing standing covers the tile, it
  is not a farmer's workplace, it is already coming down, it is kept (a technique first worked out there, D1179: Remove refuses
  it in words), or its ground holds none of the three.
- **Several fruits or crops are each named**, in crop-id order: *"Its 12 apple trees and 4 pear trees are grubbed up with it,
  planted from Year 26 to Year 31 and bearing since Year 46."*; *"12 tiles of wheat and 6 of barley standing, not yet reaped,
  and 4 more ploughed."* Trees not yet bearing: *"… planted in Year 40, and bearing from Year 60."* The wait in the last
  sentence is the first named fruit's row (`bears_after_years`), never typed.
- **The view asks** (`VillageMap.PullDownQuestion.cs`): Demolish clicked on a standing farm or orchard whose sentence is not null
  opens Move's box (D947) beside the building, its title *"Pull down {name}?"*. Nothing is marked while it is up; the game keeps
  running. *Pull it down* calls `MarkDemolition` — the one door, which judges the click again, so ground that changed under the
  question is answered in its words. *Keep it* marks nothing and leaves Demolish in hand.
- **The sim is not changed**: nothing new is saved or hashed, so no golden can move.

## 3. Edge cases

- **A farm or orchard still a site** — calling it off is an undo (D328's rule) and is not asked about: a site has no trees.
- **One already being pulled down** — Demolish on it is the cancel it always was (*"… is to stand after all."*), never asked.
- **A ruin** — its trees stand on its ground (7C §9); pulling the ruin down grubs them, so it asks the same.
- **The ground changes while the box is up** (a harvest, the year's turn) — the words are those of the click; *Pull it down*
  marks it all the same. Nothing is lost by the gap: the ground goes when the builder finishes, not at the mark.

## 4. Testing

- `PullDownWordTests` (sim): an orchard with trees says the count, fruit, years and wait; two fruits are both named; trees not
  yet bearing say *from*; a farm's standing crop and ploughed ground are counted apart; a bare farm, a bare orchard, a
  non-farm, a farm already coming down and a kept farm say null.
- The probe's `pull down:` line: Demolish on a posed orchard with trees opens the box with the sim's sentence and marks nothing;
  *Keep it* closes it and marks nothing; Demolish again and *Pull it down* marks it; a bare farm is marked unasked.
- Every guard red-checked and its reds counted (D326).

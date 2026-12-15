# The laborers' day: nobody sets out for what is already spoken for, and the barn says when one herdsman is not enough

**Status: ✅ BUILT (D1216; D1214 claimed it on `slice/laborers-day`, cut from `main` at `57ec9619`) — merged into `main` and
pushed at Joe's *"Merge and push"* (D1217).** Joe's picks are typed in this slice's session: *"a, b, c and S1"*. §3 is (a), the painted tile. §4 is (b), the coat. §5 is (c), the barn's sentence. S1, the dead
laid out indoors, is `cemetery.md §6.3` (D1215). §6, (d) the store door and (e) a stint at far ground, was put to him and not picked.

> **Where this sits.** This is step 1 of the plan to finish Phase 6 (D1214, DESIGN §4 *The finish*). It covers Joe's Willowdale
> notes round 2, the logistics study's leaks 4–7 (`willowdale-play-notes-1212b-findings.md` in the coordinator's shared notes):
> laborers walk to far clearing, go home between every errand, fetch coats kept far away, and one herdsman keeps 48 sheep.
> **Measured first**, on copies of his saves and on 24 opening valleys, before any shape was put to him. The instrument is
> `tools/harness/ZzLaborersDay.cs`.
>
> Neighbours: `storage-and-distribution.md` (D370 and D371, *one walker per buffer, one per heap*: the same rule, two errands
> over); `stock-limits.md` (D212, D408: a limit is met against the stores, the heaps, the buffers and the loads being carried, and
> now against the hands out felling); `clothing.md §3.3` (D659: the coat fetch); `livestock.md` and `warm-clothing.md §5` (the
> barn's card); `forests-and-gathering.md` (D127: the paint is a standing instruction).

---

## 1. What the measuring found

His Willowdale, autosave-1 (Spring Y66, 137 people, 31 laborers), run six years on a copy:

- **Far clearing is a stampede, not a distance.** No painted tile is ever spoken for. When logs dip under his 800 limit (they
  sit at it 25% of the time), a mean of **9.5 laborers, up to 36,** set out for *the same nearest tile*. One fells it and the
  rest arrive at a stump. Each year 86–90 clearing trips clear 7–8 tiles, and 73–76 of them end in an empty walk home (36 ticks
  each). That walking is 6.5% of every adult's time.
- **The coats are the same stampede.** He has 57 coat trips a year, and **48 arrive to find the coats gone.** Everyone without a
  coat walks to the one store holding a few, which is warehouse 1, about 40 tiles from the barn. Coat errands take 3.1% of adult
  time. The herdsman spends up to a fifth of his summer and fall on them.
- **Home between errands is not the leak** (leak 5, D777 confirmed). Deciding at the store door instead of walking home gains
  2–3 points of rest, and survival goes both ways (Ashbourne 99 → 112, Willowdale 134 → 131). Most of the leg home is free time.
- **Keeping coats nearer gains nothing.** Coats in granaries change nothing, because the tailor delivers to the nearest store
  that takes them. Taking a coat at the store door gains nothing either.
- **The sheep starve in his first winter,** and the cause is a short summer, not too few seats.
  - The herdsman cut 7 of 97 pasture tiles that year, and the barn went into winter with 531 hay. 49 head eat 1,470 over a winter,
    so 18 head starved over the four years the run went, nearly all of them that winter.
  - Later winters went in with 1,650–1,770 hay, which is enough.
  - The coat walks are much of his lost summer: with §3 and §4 the sheep starved over six years went 41 → 22 (12 in the run
    with one hand a site's tile rather than a site, §3.1).
  - A second herdsman as well took that run to 0, and his barn has two places. His typed herdsman limit is 1 (`JobLimits`), so the second
    place stands empty and the card does not say why the hay is short.
  - Separately, his barn's buffer started with about 18,000 of old meat, leather and wool. While it drains, the shearing waits,
    and the card already says so (D1184).

Elsewhere: clearing is about 1% of time on his other saves. Ashbourne's empty coat trips go 7 → 1 a year with §4.

**On the built code** (D1216, six years on copies; the opening valleys thirty years, 24 seeds):

| | before | built |
|---|---|---|
| Willowdale alive (137 at the start) | 128 | 139 |
| Willowdale clearing trips / tiles a year | 86 / 7 | 6 / 4 |
| Willowdale hands on one tile (mean) | 11.2 | 1.0 (in the per-tile run) |
| Willowdale coat trips a year | 57 (48 arriving to none) | 9 (none, in the claim's runs) |
| Willowdale adult time walking empty | 57.4% | 44.8% |
| Willowdale sheep starved (six years) | 41 | 22 |
| Ashbourne alive (101) | 97 | 96 |
| Hollowmere alive (76) / Ravenscar (51) | 83 / 67 | 84 / 69 |
| Opening valleys alive at thirty years (mean, 24 seeds) | 7.8 | 10.5 |
| The stall guard's five valleys, peak marked / nothing marked | 93 / 88 | 91 / 90 |

Clearing on his other saves goes 13 → 1, 8 → 1 and 4 → 1 trips a year. Ashbourne's one fewer is within a six-year run's
noise (99 with one hand a site's tile, 103 with sites left out of the claim).

## 2. The rule

⭐ **Nobody sets out for something already spoken for** (D370's *positional claim, no new state*, two errands over):

- A painted tile somebody is walking to, or felling, is theirs (§3).
- A coat somebody is walking to is theirs (§4).
- Every hand out felling holds an armful's room under the limit before anyone else goes (§3.2).

Each is a read of what is already hashed: a villager's state and their errand's tile. There is no new field, nothing saved and
nothing new hashed. Each is asked once per choice, never once per candidate. The asker's own errand is never counted against them.

## 3. (a) One hand a painted tile

### 3.1 Spoken for

`NearestHarvest(from, out heldBackBy, asking)` reads once which painted tiles are spoken for: every living villager but the asker
whose state is `Clearing`, at their errand's tile. That state covers both the walk and the felling. A spoken-for tile is passed
over everywhere a tile is chosen:

- **a building's site is one hand's at a time** (`NextFootprintToClear`): while anyone clears a tile of it, its pull (D157 —
  a site before nearer painted ground) passes to the next site in the queue's order, and its other tiles are ordinary painted
  ground, by distance. ⚠️ **Measured against one hand a site's *tile*:** that sent every free hand of a small village to four
  marked sites at once, and `ShippedConfigTests`' stall guard went red — its five valleys peaked at 90 marked against 96 with
  nothing marked (bar: within 4). One a site reads 91 against 90, the opening valleys 10.5 alive against 10.0, Willowdale 139
  against 134. Leaving sites out of the claim brought the stampede back (14 clearing trips a year at Willowdale);
- a farm's trees;
- what a building waits on;
- the nearest tile.

The destroy brush's red marks (D493) are a separate list and are not spoken for: a mark ends, and nothing is produced.

### 3.2 Every hand out felling holds an armful under the limit

Each spoken-for tile is a laborer out, and each holds `carry_capacity` (80) of their tile's good under the limit
(`HeldAgainstItsLimit`) until they are back, for this choice only. Without it, one hand a tile overshoots the limit: Willowdale's
logs went to 1,027–1,201 against 800.

⚠️ **An armful, not the tile's `yield_per_tile` (12 logs), and that was measured.** On the 24 opening valleys, thirty years:

| what a hand out holds under the limit | alive (mean) | valleys lost |
|---|---|---|
| nothing (the claim alone) | 4.9 | 9 |
| the tile's yield, 12 | 6.5 | 6 |
| an armful, 80 | **10.0** | 7 |
| before the claim | 7.8 | 6 |

The tile's yield is the honest count of what the stump gives, but at 400 logs it lets thirty hands out at once in a village of a
dozen, and they leave the fire and the fields. The armful keeps a small village from sending every hand to clear. Willowdale goes
the other way by a little (138 alive with the yield, 134 with the armful, 128 before); the valleys are where people die.

⚠️ A building's ground and a farm's trees are cleared whatever the limit says, as before (D212, D491). They are only counted.

### 3.3 The words

When the limit holds a laborer back, their note says who is out:

*"Nothing left to clear — you asked the village to keep 800 logs and it has 760, with 3 laborers out felling, so the ground it has
painted for that is left standing."*

*with a laborer out felling* for one; nothing when nobody is.

## 4. (b) One walker a coat

`TryFetchACoat` asks, once, how many living villagers other than the asker are `FetchingACoat` to each store, by their errand's
tile. A store is passed over when those walkers already match the coats it holds, counting every coat row (`CoatsBestFirst`). The
nearest store with a coat to spare is chosen, kind by kind, warmest first, as before. With none to spare, there is no coat errand,
and the person goes on with their day.

## 5. (c) The barn says when one herdsman is not enough

In **fall**, when the barn has a herdsman but a place stands empty, the herd is not in for the winter (hay for fewer days than
winter has), and the pasture is still being cut (`HayIsShort`), the card's sentence ends:

*"49 head grazing 97 tiles (room for 48) — hay for 11 winter days of 30; one herdsman isn't getting the winter's hay in for 49
head — barn 1 has a place for another: raise Herdsmen in Professions."*

With two herdsmen and a third place it says *two herdsmen*. Otherwise the card is unchanged. It is words only: no rule changes,
and Joe's typed limit is his.

## 6. Put to Joe and not picked

- **(d) Decide at the store door** instead of walking home (leak 5): D777 holds (§1).
- **(e) A stint, or a cart, at far ground:** after §3, walking to clear ground is 0.4% of Willowdale's day.

## 7. Tests (written first)

`LaborersDayTests`:

1. Two laborers and one painted tile: the second does not set out for it. With two tiles they take one each.
2. A house's site of two tiles and a tree at the second laborer's feet: alone, the site comes first; while the first laborer
   clears its first tile, the second goes to the tree, not the site's second tile; the first keeps their own errand; and once
   they are done, the site's next tile goes to the next hand.
3. A tile the asker is already walking to is still theirs (the asker is not counted).
4. Logs an armful under the limit, with one laborer out felling: nobody else sets out, and the note says *a laborer out felling*.
   Nobody out: the tree is the next errand.
5. One coat in the only store, and somebody already walking to it: a second coatless adult does not set out. With two coats, they do.
6. The barn's sentence in fall, short, with one herdsman of two places: names the second place. With both places taken, or the
   winter's hay in, it does not.

## 8. Acceptance

The tests above, red-checked. The four checks. Any golden that moves is explained by ablation. His Willowdale re-measured on the
built code. Joe sees it in a window on a copy of his save, and the merge waits for his word.

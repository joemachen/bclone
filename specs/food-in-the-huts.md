# Food in the huts — carrying it in before a family starves beside it

**Status: ✅ BOTH PIECES MERGED INTO `main` WITH `slice/w6-fever` AT JOE'S WORD (D967) AND PUSHED (D968).** ⭐ **§5a, a hut
emptied only as far as the stores have room, and food that finds the room gone back into the hut (D1280, Joe: *"Build (A)"*),
BUILT — 2 tests, 8 mutants, 7 red — and ⭐ MERGED INTO `main` AT JOE'S WORD (`28149a61`, D1281); PUSHED.** ⭐ **§5b, a fisher casts
only what the hut can take (the economy review's F8, D1304; Joe: *"yes"* to fixing the fish heap), BUILT on `slice/fish-heap` — 1
test of 4 cases, 5 mutants, 5 red.** *(Read "🔨 BEING
BUILT … Unplayed" until D1220, Phase 6's gate.)* **History:** 🔨 BEING BUILT on `slice/w6-fever` (Joe: *"4 + 7 + warning"*, then *"(a) The hut's own cart"*, 2026-11-28).
✅ Piece A (§3 the marketers first, §4 the warning) BUILT — D964 (`FoodInTheHutsTests`, 14 mutants, 17 reds). ✅ Piece B (§5 the hut's cart) BUILT — D965 (13 mutants, 21 reds; measured with the real code: starved 44 → 5, alive 1,072 → 1,155). Unplayed.**

> **Where this sits.** Joe's Ravenscar, Year 26: *"Help me understand how these people have nothing to eat"* — the bar read
> 2,742 food and the Fuller family starved. Traced on his save (§1), then seven ideas of his and Claude's were measured on
> 38 of his saves (§2) and he chose three. Joe, after the trace: *"the problem is not enough bodies, villagers. can we brainstorm
> some innovative solutions before choosing b?"* — **(b)**, a hungry household taking an armful straight from a hut, was set
> aside; **D370's rule stands: a hut is emptied by its own worker and by the marketer, nobody else.**
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*
> *(Read "not pushed" until D1308: every commit above is on `origin/main`, which reached `5195c89b` on 2026-12-18.)*

## 1. What the trace found (Ravenscar, Spring → Fall Year 26)

- **Where the food was.** 2,742 held: **1,914 meat in the lodge and 434 fish at the fishing hut; 318 on the shelves.**
  Households take only from shelves (D370, D372). The bar's *"lasts 3 seasons"* counts the huts (D161, D394).
- **Why it stayed there.** The player kept **one hunter of three seats**, so one man was the hunter and the only carrier, 80
  an armful. In the 272 ticks before the death he carried **103**, walked home or rested **91**, and fetched for his own family
  from empty shelves **64**; he hunted **0**. The fisher fished **12**. **1,470 food reached the shelves; the village ate
  ~1,900**; the larders fell 1,247 → 643.
- **Why the Fullers.** With the shelves near empty, every armful that lands is taken by whoever is nearest. The Fullers — the
  newest family, a farmhand at the west edge, a miner at the east — lost every race: Ulnes walked **55 ticks** chasing armfuls
  to three granaries and came home with nothing; one fetcher a household, so Galeiel walked to the mine at full hunger. The
  larder ran dry at tick 12238; Aldret died at **12266**; Ulnes reached 77 wheat at 12268.
- **Not the fever slice:** with `fever_days` 0 the same three die on the same days.
- **Three hunters from Spring saves everyone** (meat to the shelves 1,069 → 2,334 in the year); a lower meat limit does not.

## 2. What was measured — seven ideas, 38 of Joe's lived-in saves, ten years each

A scratch prototype outside the repo (`ZzCarry`, one switch an idea), every save run on unattended. Five villages starve
unchanged; one (`thornfield-burrow-lark-75`, five people) dies alike under every arm — another cause. The other four starve as
the Fullers did.

| Arm | Starved | Alive | Cold | Calm villages* |
|---|---|---|---|---|
| as shipped | 44 | 1,072 | 63 | — |
| 1 the producer brings the catch home | 21 | 1,105 | 60 | −1 |
| 2 the producer rests at the hut | 7 | 1,128 | **76** | 0 (one −11) |
| 3 anyone passing drops an armful off | 33 | 1,082 | 66 | **−10** |
| 4 the producer carries 2 armfuls | 13 | 1,134 | 68 | +12 |
| 4 at **3 armfuls** (the cart's) | **5** | 1,135 | 70 | — |
| 6 a child carries for a parent's hut | 46 | 1,087 | 63 | +11 |
| 6b any child carries | 16 | 1,138 | 54 | +19 |
| 7 the marketers first while the shelves are thin | 15 | 1,108 | 63 | 0 |
| **4 + 7** | **5** | 1,143 | 68 | +12 |

\*The 33 villages that never starve: the change in the living at the end — the harm check.

**The warning (8)** — the shelves under **10 food a head** and a food hut swollen: on before **every one of the 44 hunger lines**
in the three villages it covers, at least **233 ticks** (half a year) ahead; **never on** in the 33 calm villages (at 20 a head it
came on briefly in three). It cannot see a village starving for another reason (oakhaven's two, thornfield's five).

⚠️ Unattended runs: nobody adds a hunter. Joe's own play is the evidence the stall is real.

## 3. Piece A — the marketers first while the shelves are thin (idea 7)

- **The rule.** `PlanMarketErrand` (D372) offers the counter first, a dead larder second, a buffer last (*"when nothing more
  pressing"*, D370). **While the shelves hold less than `market_huts_first_per_head` (15) food a head** (`FoodInGranaries` <
  15 × the living), a **swollen** food hut (`BufferIsSwollen`: a hunter's lodge, a fishing hut, a forager's hut at half its room
  or more — ⭐ **since D1184 any standing workplace's food buffer at half its room, the barn and the farm too**; the kind list
  `IsAFoodHut` is gone, `food-reaches-the-table.md §3.2`) worth clearing, whose good is a food and that nobody is already walking to, **comes first**: the cheapest from where
  the marketer stands. With none, the old order runs unchanged. Shelves at or above the line: the old order, byte for byte.
- **Why it is the marketer's.** Joe's D370 named two carriers: the producer, then the marketer. Nothing about who may empty a
  hut changes; only the marketer's order, and only while the families are short.
- **Where it goes.** The buffer leg as it is: to the market (`CollectingForMarket`), with the market's cart when it is parked
  at the door (§13.2). A counter is a shelf (`StoreBuilding.Gives`), so it feeds the families either way.
- **`market_huts_first_per_head`** in `sim.config.json`; **0 turns the rule off**; validated ≥ 0.

## 4. Piece A — the warning (idea 8)

- **When.** The shelves under **`hut_warning_per_head` (10) food a head** and a food hut swollen — `SimWorld.FoodWaitingInAHut`
  names the hut holding the most food.
- **What the card says.** The hut's card already speaks for a swollen hut (`SwollenBufferNote`, D394, D683). While the warning
  holds, the sentence leads with it: *"Only 318 on the shelves for 22 people, and 1,914 waiting here — Agward carries it in
  alone. More hands here, a handcart for the hut, or a granary beside it would bring it in."* The workers named, or *"nobody is
  carrying it"*.
- **What the log says.** At each season's turn while it holds, a **Warning** line: *"The food is waiting in the huts — 1,914 in
  the hunting lodge, only 318 on the shelves for 22 people. More hands at the hunting lodge, a handcart for it, or a granary
  beside it would bring it in."* Once a season, never per tick; derived from the clock, so nothing is saved.
- ⭐ **The handcart is offered only once the village can make one** (D1381): before the carpenter's workshop is learned, the card and the
  log say more hands or a granary. (`WhatWouldBringItIn`, which also offers it only to a hut with none, §5.)
- **`hut_warning_per_head`** in `sim.config.json`; **0 turns it off**; validated ≥ 0. ⚠️ A season's turn can be up to a season
  late on the log; the card is live.

## 5. Piece B — the hut's own cart (idea 4, Joe: *"(a) The hut's own cart"*)

`handcart.md §13`'s works' cart, **one more owner of the same good** (Joe's own words for §13): a hunter's lodge and a fishing
hut own a handcart as the market and the post do.

- **The owners.** `Workplace.IsAHutCartOwner`: a standing hunter's lodge or fishing hut with seats. `IsACartOwner` (§13.2) now
  covers them too, so the fetch, the wear, `HandcartsWanted` (the carpenter's stop and hiring), the loss on a seat lost, a
  death or a leaving, and the card's line read them unchanged. ⚠️ **Not the forager's hut** — Joe's ask named hunters and
  fishers; a forager's buffer is a gather or two.
- **The fetch.** A worker of a hut with no cart, free (§13.2's `TryFetchTheWorksCart`), walks for one from the row's stores and
  pushes it to the hut, where it is **parked at the door** — asked first in the hunter's and the fisher's own branch. The walk in
  ends under the market's arrival (`PutItInTheMarket` parks any works' cart at its own building); a hut's arrival of its own
  scored zero on the red-check and was deleted (D965).
- **Taken at the door.** A worker clearing their own hut (`TryClearOwnBuffer`'s arrival, `TakeFromTheBuffer`) takes the cart
  when it is parked there, nobody has it out (one pusher a hut) and the hut holds **more than one armful** of the good worth
  clearing; the load is **`cart_armfuls` × `carry_capacity`** (240) of it.
- **Back to the hut, not home.** A carted load hauled to the stores goes by `HaulOrSetDown` as every load does; then the
  pusher **pushes the cart back to the hut** (the `ClearingABuffer` walk, *"pushing the lodge's handcart back"* with empty arms),
  and at the door loads again if the hut still holds more than an armful, or **parks it** — a round trip, one use worn
  (§13.2). The cart lives at the hut, where the next carry begins; it never goes hunting or fishing.
- **Pulled away.** A pusher a need takes elsewhere (warmth, eating, the family's emergency) keeps the cart in hand, as the
  market's does; their next decision returns it to the hut first (`Decide`'s works-first clause). A night at their door is
  possible and wears nothing (§13.2b).
- **What it says.** The card's cart line (§13.5) as for the market; the swollen hut's sentence offers *"a handcart for the hut"*
  only while the hut has none.
- **Save, hash.** `Workplace.HandcartUses` and the two villager flags are saved and hashed already (§13.2, format 12) — a new
  owner is a new combination of old fields. **Save format stands.** A golden run with a lodge or fishing hut and a handcart
  on a shelf moves; proven by ablation if so.

## 5a. Emptied only as far as the stores have room (D1280, Joe: *"Build (A)"*)

**Why.** Joe's Ravenscar, Year 70 (D1279): a fish heap of 3,647 on the tile of granary 6 — the one granary of seven set to take
fish, and nearly always full of other food. Every fish on it came out of the fishing hut: the clearing starts when
`SomewhereToPut` finds *any* room, and the cart then takes **240 whatever room there is** — the granary took the 20 or so it
had and the rest was set down at its door (D370's last resort). Fish in the hut were counted, safe and fetchable by a marketer;
on the ground they were none of those, drawn under a roof, and still counted against the limit (D407), so the fishers stood
down while the stores held 20–200.

**The rule.** Whoever empties a workplace's store **into storage** — its own worker or a laborer at a swollen buffer, the two
who arrive by `TakeFromTheBuffer`, armful or cart — takes of each good **no more than the storage has room for it, all of it
together**: `SimWorld.StorageRoomFor`, Σ `RoomFor` over the storage buildings that `HasRoomFor` it — the very set
`SomewhereToPut` asks, so the decision to go and the load taken never disagree. What does not
fit **stays in the hut**, where it was. The load then goes by `HaulOrSetDown` as before, onward store to store while any has
room (D407), so all of it fits somewhere.

- **The cart is still taken** for more than an armful in the hut; it carries what fits. A cart taken for 20 is a short trip,
  not a wrong one.
- **Not the marketer.** A marketer collecting at a hut (`Fetching`, the same `TakeTheArmfulThatSentThem`) carries to a
  counter first (D358), sized by what the counter wants; storage's room is not their measure, so they take as before.
- **Nothing else changes:** a producer's own fresh catch with the hut full (`Complete`'s `Fishing` overflow, the hunter's
  and farmer's), a felled tree's remainder, a store emptied by the player — those are D96's and D370's last resorts and
  stay so. The rule is about goods that already sit counted in a hut.
- ⭐ **And food that finds the room gone goes back into the hut, not onto the ground.** The room a load was taken for can be
  gone when it arrives — two carriers see the same 30, or the tidiers fill the granary with the heap itself, as Ravenscar's did.
  A fisher or hunter holding **only food**, with no store left to walk on to, takes it back to their own hut while it has room
  (`TookItBackToTheHut`, on arrival at a full store and on the walk when no store will take the good at all): the walk is the
  cart's walk back, `ClearingABuffer`, said on the card as *"taking it back to the hut — no store has room"*, and counted
  against the limit on the way as any carried load is. At the hut it goes on the shelf and nobody takes it out again until
  there is room.
- ⚠️ **Still to the door:** a laborer's load (they have no hut), a hut worker's non-food (hides, or logs tidied off the
  ground — a lodge is no woodpile), a fresh catch with the hut full (above — ⭐ a fisher's no longer cast at all since §5b; a
  hunter's still), and anything when the hut is full too. Loads in
  transit are not subtracted from the room — one more read of every villager per take, for an overlap the carry-back now
  mostly catches. Written down, not hidden.
- *Passed over (D1279):* (B) a heap carried to a market with room — undoes D199's *"never the market"*; (C) nothing in the sim.

## 5b. A fisher casts only what the hut can take (the economy review's F8, D1304; Joe: *"yes"*)

**Why.** §5a kept the hut's own emptying off the ground but left a fresh catch with the hut full going to a store in the
fisher's arms, and to the grass when no store had room on arrival. The economy review (2026-12-17, `review-economy.md` F8) found
the heap still growing on the D1280 build. Traced on a copy of Ashbourne (Y73, `ZzFishHeap`): four fishers at a catch of 280 fill
an 840 hut in three casts. The fisher whose catch did not fit carried 376 to the one granary set to take fish, which the others'
carts had filled meanwhile; 289 went down at its door. The hut was full too, so §5a's carry-back had nowhere to put it back. At
Ravenscar there was no room at all. And a heap counts against the limit (D407), so it then stood the fishers down anyway.

**The rule.** A fisher casts only when the hut can take **the whole of the next catch** (`SimWorld.TheNextCatchWillNotFit`,
asked of `NextCatchOf`: vigour, then technique, then tool — the cast's own arithmetic, no dice, so the hut is asked about the
catch it will really get). When it cannot:
- **the hut is carried in first** if any store has room (`TryClearOwnBuffer`, asked whether or not the hut is "full" by a
  load's measure — a tool lifts a catch over `fish_yield`);
- **otherwise the fisher stands down**, says why on the card (`WhyTheCatchWaits`: *"The hut is full and the catch has nowhere
  to go — no room: the one store set to take it is full; 6 more could take it but are set not to."*, the ground's own reason;
  or *"The hut is full — waiting for it to be carried in."* while somebody else is carrying it), and falls through to tidying
  the ground, a harvest's help, or home.
- ⭐ **And straight from a catch, too.** A catch that fit was followed by the next cast without passing `Decide`; it now goes back
  to `Decide` when the next catch will not fit.
- ⚠️ **Fishers only.** A hunter's fresh kill with the lodge full still goes by §5a's door; no village measured shows a meat heap
  worth the change (Ravenscar's meat on the ground 28–169 over two years). Written down, not hidden.
- ⚠️ **What is already on the ground** is carried in as before, by the tidiers, an armful at a time, while a store set to take
  fish has room. Nothing new reaches the heap, so it shrinks as the village eats. At Ravenscar the one granary set to take
  fish is always full of other food, so the heap shrinks slowly and still counts against the limit; ticking fish on a second
  granary (Joe's own fix, D1279's (C)) clears it in two years.

**Measured** (`tools/harness/ZzFishF8.cs`, copies of his newest saves, two years on with nobody at the controls; one run is one
trajectory):

| | Ashbourne Y73–74, before | after | Ravenscar Y70–71, before | after | Ravenscar, after, fish ticked on every granary |
|---|---|---|---|---|---|
| Fish on the ground (start → year 1 → year 2) | 876 → 56 → 779 | 876 → 814 → 382 | 3,647 → 2,562 → 2,501 | 3,647 → 2,435 → 2,333 | 3,647 → 1,952 → **0** |
| The heap ever grew | yes (+289, +723) | **never** | no | no | no |
| Fish caught (a year) | 3,640, 5,061 | 3,615, 3,407 | 945, 933 | 630, 403 | 1,041, 2,549 |
| Fish in the stores, mean | 2,395, 2,420 | 2,525, 2,434 | 98, 107 | 98, 121 | 121, 1,291 |
| Days the fish limit was met | 113, 106 | 113, 113 | 116, 118 | 116, 116 | 115, 92 |
| Smokehouse idle days | — (none) | — | 69, 73 (no 20 fish in reach) | 69, 71 | 57, 88 (36 + 35 at his 1,000 smoked-fish limit) |
| Food eaten | 12,846, 12,807 | 12,747, 12,855 | 8,361, 8,340 | 8,361, 8,331 | 8,415, 8,316 |

The fewer fish caught are fish the heap would have taken: both villages' fish limit was met most days either way, and nobody
ate less. **The smokehouse is not this rule's to fix:** at Ravenscar it waits on a store within reach holding 20 fish, and the
one granary set to take fish is full. Ticking fish on a second granary feeds it.

## 6. Tests — `tests/Kith.Sim.Tests/FoodInTheHutsTests.cs`

Piece A: the marketer goes to a swollen hut first while the shelves are thin, and to the counter first otherwise; the rule off
at 0; never a hut somebody is clearing; never a hut holding no food. The warning's predicate on and off at the line, the card
sentence, the season's log line once a season and not at 0. Piece B: the hut fetches a cart; the worker takes it at the door
and carries three armfuls; it is pushed back and parked, a use worn; never taken for one armful; one pusher a hut; never taken
hunting; the seat lost leaves it at the hut; `HandcartsWanted` counts a hut without one. §5a: a swollen lodge, its cart parked,
the one storage that takes meat with room for 30 — no load out of the lodge is bigger than the room storage had, and the rest
stays in the lodge; a hunter's armful that finds the granary full goes back into the lodge, nothing on the ground, said on the
card and counted on the way. §5b (`AFisherCastsOnlyWhatTheHutCanTake`, four cases): the hut unable to take the next catch and no
store set to take fish — never cast, said on the card, nothing on the ground; a store with room — the hut carried in by the
fisher, never stood down waiting, and so with an iron tool lifting the catch over a load; an empty hut — fished into, filled to
the brim, then stood down.
Every guard red-checked (D326).

## 7. Definition of done

Spec, tests and code in the same commits; the four checks (CLAUDE.md); measured again with the real code on the 38 saves;
Joe's play. Merging and pushing at his word.

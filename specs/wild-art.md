# 7E's pictures — the game by kind on the map, the hunter trapping, the six wild goods carried and piled, and their icons (A502)

> **Status: ✅ BUILT ON `art` (A503) AND MERGED INTO `main` (A504, `38cf83d3`), NOT PUSHED; ⭐ THE DUCKS' SWIM AND THE RABBIT'S TINY HOPS (§5, A514, Joe's Ravenscar notes) BUILT ON `art` AND MERGED INTO `main` AT JOE'S WORD (A515, `58a637fc`), NOT PUSHED — every pick my own recommendation, made under Joe's overnight word (relayed by the
> coordinator, 2026-12-16: *"power through the rest of the content packs with your best judgment"*), his to overrule in the
> morning; mocked and built the same night, no sheet put to him first.** Art lane (CLAUDE.md *Two tracks*), branch `art`. The
> request is `wild-split.md §8` (D1245–D1247). Mocks outside git: `D:/Projects/brushes/wild/` (`7e_wild_looks.jpg` the sheet;
> `game/` a scratch copy of `art` at `18d413be` with the working files; `patch.py` and `VillageMap.LookWild.cs` the temporary
> hook; `render.gd`, `run.sh` and `shots1-4.json` the windowed render; `icons/` the icons' Photoshop script and PNGs;
> `mutate.py` the red-checks).

## 1. What was there, read off the code (`18d413be`)

- **The animals:** `DrawTheWoods` drew one deer per forest tile in 24 (`TilesPerAnimal`), roaming its wood (`Roam`) — the
  woods' game as *a picture of a number*, never entities (A298). Nothing on the riverbank or by the fields. The sim says which
  ground a tile is — `WildGroundAt(tile)`: deep wood, wood's edge, riverbank, fields or none — read off the terrain, never
  stored; and which game a hunt ending on a tile takes (`GameAt`). There are no animals in the sim to draw.
- **The hunter** drew the bow and its two-part phrase (draw, loose) for every hunt, trapping or not — the sim's `GameAt` on the
  errand's tile says rabbit, and rabbit's row is `trapped`.
- **Carried:** venison and boar as meat's joint; rabbit, wildfowl, nuts and roots fell to the default grey oval. **Piled:** the
  meats as meat's joints in meat's red; the rest as sacks.
- **Icons:** `goods/nuts`, `roots`, `venison`, `boar`, `rabbit`, `wildfowl` on the probe's `ArtAwaited`; their rows showed
  glyphs, their colours the stand-ins in `GoodsPalette` (kept: they are the icons' own colours).

## 2. The looks (windowed, `--screen 1`, on a copy of his Ashbourne `larch-heath-28` autosave-1, Spring Y73)

The hook learns trapping, finds a deep-wood, a wood's-edge, a riverbank and a fields tile, poses three hunters trapping (two at
the run, one walking out) and one hunting deer, six carriers each with one of the six goods, and offers the six to every store.
Shots at play zoom and close, in summer, autumn and winter. ⚠️ Godot found one screen, so the window opened on the main
monitor (A452's trap).

### 2.1 The animals, by the sim's own ground

Each tile's animal is the one its ground's hunt would take (`wild-split.md §5`): **deer** in the deep wood, **boar** at the
wood's edge, **fowl** on the water beside a riverbank tile, **rabbits** on the fields — the same ground read as the sim's, so
felling a wood's heart turns its deer to boar the day it becomes edge. The woods keep their rate (one in 24 forest tiles, deer
or boar); the open grounds draw one tile in 18 (`OpenTilesPerAnimal`, chosen off a scrambled hash so the field's rabbits are
not the woods' tiles). A tile with no game ground draws nothing new.

- **Deer** as they were (A298).
- **Boar** on the sheep's frame (`DrawTheLook`): low (leg 0.07), dark brown, a bristled crest along the spine, a pale snout
  disc and a tusk — three new optional parts of `BeastLook`, null for the sheep.
- **Fowl** as a mallard pair on the water: the drake's green head and white ring, the duck brown, each with its reflection and
  a ripple; drifting slowly on the season's clock and bobbing. *(Superseded by §5, A514: they swim up and down a reach of the river.)*
- **Rabbits** brown with a pale belly, long inked ears and a white scut, sitting 0.82 of a hop and then hopping, within 0.9 of a
  tile of home, never on water, rock, iron, forest or a building. *(A514, §5: about one hop in three is led by a run of tiny hops.)*
- With the watercolour off, the woods' discs as before — byte for byte.

### 2.2 The hunter trapping

When the hunt's game is `trapped` (rabbit), the hunter lays the bow by: **on the way** (`TravelingToGame`) a coil of snare cord
at the side; **at the run** (`Hunting`) bent over (`SnareStoop` 0.15) setting a peg and noose at the ground, then drawing the
cord — the two beats `SnareSet` and `SnarePull` on a slow phrase (1.8 s), **no second part, so no arrow**. Coming home with the
rabbits is the brace on the shoulder, no snare. A child never traps.

### 2.3 Carried and piled

- **Carried:** venison as a haunch with the tawny lower leg and hoof; boar as meat's joint with a dark rind; rabbits and fowl
  as a brace hung from the shoulder (the rabbits' ears down, the fowl's green heads); nuts and roots in baskets, nuts as small
  ells, roots as three knobbly limbs. The four game on the shoulder, the two forage in the arms.
- **Piled:** nuts and roots in the produce baskets; venison and boar joints each in its own colour (meat keeps meat's red);
  rabbits and fowl laid as braces.

### 2.4 Icons

Six woodcut icons in the goods' Photoshop script, 80² masters: nuts (three hazelnuts, a husk and a leaf), roots (three knobbly
roots tied, a leaf tuft), venison (a leg with tawny hide on the shank and a cloven hoof), boar (the head, crest, snout and
tusk), rabbit (hung by the hind legs from a peg), wildfowl (a mallard drake).

## 3. The picks — ✅ all as recommended, under Joe's overnight word, his to overrule

1. **The animals by the sim's ground** — deer, boar, fowl, rabbits where their hunts take them (passed over: every kind
   everywhere; animals only near a lodge — neither drawn).
2. **Rabbits always by the fields**, whether or not trapping is known — they are there before the village can take them
   (passed over: shown only once trapping is known).
3. **One open tile in 18** (passed over: the woods' own one in 24 — not tried in the window; a little thinner).
4. **Fowl a mallard pair on the water** (passed over: a single bird; on the bank).
5. **The boar low and dark with crest, snout and tusk** (passed over: a dark sheep).
6. **The rabbit darker than its icon** (`#86705e`) and larger than life, so it reads on ploughed earth and snow (the icon's
   grey-fawn vanished on the furrows).
7. **The trapper lays the bow by**, the coil on the way, bent at the run over peg and noose, no arrow (passed over: kneeling;
   the bow kept in hand).
8. **Carried:** venison a leg with its hoof, boar a joint with rind, the small game as braces, the forage in baskets
   (passed over: all four meats as meat's joint).
9. **Piled:** baskets, joints in their own colours, braces.
10. **The icons as drawn** (passed over: venison as a plain joint, which read as a frying pan at 20 px; boar as the whole
    animal — not drawn).
11. **Files outside the art table**, listed for his review:
    - `VillageMap.cs` (`DrawTheWoods` asks the ground);
    - `VillageMap.Beasts.cs` (`BeastLook`'s crest, snout and tusk);
    - `VillageMap.People.cs` (the snare's key, `TrappingWork`, `TrapsAt`);
    - `VillageMap.Rhythm.cs` (the snaring phrase);
    - `VillageMap.Piles.cs` (baskets, joints, braces);
    - `VillageMap.PeopleProbe.cs` (the probe line wired);
    - `PersonPainter.cs` (`FigureKey.Snare`, `Tool.Snare`, its beats, the six carried);
    - `GoodsPalette.cs` (a comment: the stand-ins are the icons' colours);
    - `Main.UiIconsProbe.cs` (the six taken off the owed list);
    - new: `VillageMap.Wild.cs` and `VillageMap.WildProbe.cs`.

## 4. The build (A503, as built)

- `VillageMap.Wild.cs`: `WildBeast`, `BeastOn(ground)`, `OpenTileHasOne`, the boar's look, `RabbitHop`, `Wander`,
  `DrawTheWildOn`, `DrawAFowl`, `DrawARabbit`. Drawn from `DrawTheWoods` only when people are painted; nothing new is stored
  and nothing is rebuilt a frame but the draw itself (the ground read is the sim's nine-tile look).
- `PersonPainter.cs`: `FigureKey.Snare` → `Tool.Snare`, its beats `SnareSet` and `SnarePull`, `SnareStoop`; the six carried.
- `VillageMap.People.cs`: `PersonKeyOf(..., traps:)` sets `Snare` for an adult hunter on the hunt's way or at its run when
  `TrapsAt` (the errand's game is `trapped`); `VillageMap.Rhythm.cs`: `PhraseOf(..., snaring:)`.
- **Probe** `wild game:` (`VillageMap.WildProbe.cs`, on the people's line after `animals:`). Every expectation is named here:
  - the four grounds each their animal, none for none;
  - the open tiles' rate measured over 120² between one in 13 and one in 25 (18.3 measured);
  - a rabbit sits 0.7–0.92 of a hop and lifts in it *(0.6–0.92 since A514, §5, with its runs of tiny hops)*;
  - the boar low, darker than the deer, with crest, snout and tusk; the sheep with none;
  - the snare for an adult hunter trapping, on the way and at the run, holding it; none for a bow hunt, for one coming home
    with the rabbits, for a child or a forager;
  - the trapper painted unlike the bowman, setting unlike pulling, the coil unlike the bow;
  - the snaring phrase has no second part and plays only its two beats; the bow's keeps its loose;
  - the four game on the shoulder, the forage not; the six carried each its own **shape** — the good's own pixels, where the
    figure carrying it differs from the same figure empty-handed, measured as the pixels in one and not the other over those
    in either; two are one shape under 5% (clean, the closest are nuts and produce, 9% apart; a kind drawn in another's
    shape measures 0–2%) — none as meat's joint or forage's heap; the boar told from meat's joint by its rind (over 20 dark
    pixels more than meat's: 29 drawn, 13 with the rind taken off);
  - nuts and roots piled in baskets, never sacks; venison and boar joints each its own colour, not meat's; rabbits and fowl as
    braces with ears and heads, no joint.

  The icons are checked on `ui icons:`.
- **Red-checks** (D326): 20 mutants in five batches, 20 red, counted in A503 — two zeros found on the way and mended (the
  carried check's exact match and its rind threshold). ⚠️ The draw calls themselves cannot be probed (no probe draws a frame, D340); the
  window is their proof.

## 5. Joe's Ravenscar notes — the ducks' swim and the rabbit's tiny hops (A514)

His words (2026-12-16, relayed by the coordinator): *"ducks should swim/move up and down the river more smoothly. they dont seem
to move often and maybe jump when they do?"* and *"the rabbit's hop is cute af - would like to see an additional animation
sprinkled in with a few tiny hops"*.

**Why the ducks looked still, then jumped** (read off A503's code): their drift ran on `season × 0.006`, about 0.003 tiles a
second at 1× — still, to the eye — and `Wander`'s step-back moved them a third of their reach at once wherever the drift's
point crossed onto the bank: a jump. The duck sat at `−0.17 × facing` from the drake, so every turn jumped her 0.34 tiles too.

**The ducks now** (`VillageMap.Wild.cs`; ⭐ and since A538 a pair now and then flies off, or comes in: `skies.md` §2.4):
- **A reach of river** (`FowlReach`): the longest straight run of water through the tile beside their bank — a row, a column or
  a diagonal — up to `FowlReachTiles` (3) each way. Every tile on it is water, so nothing is ever stepped back. A pool of one
  is a reach of nought: the pair sit still and bob. Kept per bank tile until `TerrainGeneration` moves (CLAUDE.md: never
  rebuilt a frame).
- **Legs** (`FowlGlide`): one leg every `FowlLegTicks` (16) sim ticks — about 21 s at 1×, 2 s at 10×. The pair glide for
  `FowlGlideShare` (0.65) of a leg, easing off and easing in (smootherstep), then sit, dabbling. Each leg ends at a spot off a
  hash of the seed and the leg's number, alternately in the reach's two halves, so they go up and down the river by varying
  lengths. Continuous: a leg starts where the last ended.
- **The duck** follows the drake on his own line `FowlDuckLag` (0.06) of a leg behind, sitting 0.12 tiles beside and 0.1 below
  him — so she trails him round a turn instead of jumping past, and they read as two birds when they rest.
- Facing: the way the leg goes along the reach (left or right on screen; for a reach straight up the screen, down is right).
  The ripple shows only while gliding.

**The rabbit now**: about one hop in three (`RabbitShuffles`, `RabbitShuffleShare` 0.35, off the seed and the hop's number) it
sits a while, makes `RabbitTinyHops` (4) tiny hops, sits again, then makes the big hop as before. The tiny hops go
`RabbitTinyTiles` (0.3) tiles together — never more than `RabbitTinyMostShare` (0.6) of the way to the next spot — and lift
`RabbitTinyLift` (0.5) of the big hop's height, so the stretch and the laid-back ears show in each. ⚠️ **First built as a share
of the hop (0.3 of the way): on a short hop that was a pixel at the closest zoom, and the window showed nothing** — so in tiles.

**Probe** (`wild game:`): the rabbit sits 0.6–0.92 of the time (77% measured); over 60 hops, every hop meant to be led by a run
is led by three or more low arcs (22 of 60), between 10 and 35 of them, and no step along jumps (largest 0.017 of a hop); the
tiny hops go 0.3 tiles on a long hop and most but not all of a short one; a reach of a bending two-wide river is six tiles of
water, a pool of one is still; the ducks glide 50–80% of the time (65%), never more than 0.01 of the reach in 0.001 of a leg,
over the whole reach, turning at least once in three legs (24 in 40). **Red-checks** (D326): 7 mutants in two batches on scratch
copies (the worktree never mutated), **7 red, no zero**: the tiny hops a share again, the reach unchecked for water forward,
the glide snapping half way, the big hop from 0 after the run (a 0.3 jump), nine hops in ten led by a run, a glide share of
0.1, the shortest reach picked.

**Seen** windowed (`--screen 1`) on a copy of his Ravenscar `pine-timber-15` quicksave (Fall Y36) through a temporary uncommitted
hook, the animals' clock stepped 0.375 ticks a frame: the before/after GIF and the rabbit's frames are in the notes folder
(`ravenscar-ducks-before-after.gif`, `ravenscar-rabbit-tiny-hops.gif`, `ravenscar-rabbit-frames.jpg`).

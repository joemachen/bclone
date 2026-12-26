# 7F's pictures — pigs, hens and goats on the pasture, the sty and the coop, the herdsman feeding the hens and at the slaughter, pork, chicken and eggs (A505)

> **Status: ✅ BUILT ON `art` (A506) AND MERGED INTO `main` (A507, `95bdfca7`), NOT PUSHED — every pick my own recommendation, made under Joe's overnight word (relayed by the
> coordinator, 2026-12-16: *"power through the rest of the content packs with your best judgment"*), his to overrule in the
> morning; mocked and built the same night, no sheet put to him first.** ⭐ **A551 (on `art`, not merged): a pig is told by its pork,
> not its woods (§2.1), for D1339's pigs on open pasture.** Art lane (CLAUDE.md *Two tracks*), branch `art`. The
> request is `farmyard.md §8` (D1248–D1250). Mocks outside git: `D:/Projects/brushes/farmyard/` (`7f_farmyard_looks.jpg` the
> sheet, `out1/figures.png` the figures; `game/` a scratch copy of `art` with the working files; `patch.py` and
> `VillageMap.LookFarmyard.cs` the temporary hook; `render.gd`, `run.sh` and `shots1.json` the windowed render; `icons/` the icons'
> Photoshop script and PNGs; `red/` the red-checks).

## 1. What was there, read off the code (`3262c33a`)

- **The beasts:** 7F's stand-in (`FarmyardStandIn`, D1249) drew a pig, a hen or a goat as a coloured disc — pink, white, brown —
  at the spots the cows and sheep use (`SimWorld.HerdScatter`, `HerdHomeTile`). The herd is a head count on the barn; there are no
  beasts in the sim to draw. The row says what a kind is, never its id: `Grazes: wood` (pigs — `MeatGood: Pork` since A551, below), `Lays` (hens), `GrazesSteep` (goats),
  `SlaughteredInAutumn` with `KeptOverWinterPercent` (pigs and hens), and `WinterStock(barn)` is how many are kept.
- **The barn** kept its own picture whatever it held; its yard strip (A86) a trough, the hay rick and the fleeces.
- **The herdsman** drew the crook's tending and the cull's pose for pigs and hens alike; the card's words (`SayTheFarmyardWork`)
  already said *"gathering the eggs"* and *"at the slaughter"*. The cull happens at the barn (`Culling` at `barn.Position`).
- **Carried and piled:** pork and chicken as meat's joint; eggs the grey oval and sacks.
- **Icons:** `goods/pork`, `chicken`, `eggs` and `beasts/pig`, `hen`, `goat` on the probe's `ArtAwaited` (D1250); the Beasts tab
  showed the barn's picture.

## 2. The looks (windowed, `--screen 1`, on a copy of his Elderwood `wold-brook-99` autosave-1, Winter Y51)

The hook takes his first barn and keeps it as each kind in turn, posing two hands (one at the season's work, one walking out),
the season mocked through `GrownShare` and `FarmWorkOf` only, and the barn's buffer filled. Shots at play zoom and close, in
each season; carriers of the three goods; a stockpile of them; and his cattle as a control (unchanged). None of his barns is by
steep ground, so the goats were posed on his ordinary pasture.

### 2.1 The beasts

- **Pigs** on the cows' and sheep's frame (`BeastLook`, `DrawTheLook`): pink (`#d69a90`), round and low on short legs (0.06), the
  snout's disc and a curled tail; **one in three** with a dark patch on the flank, by the head's scatter hash. Three optional parts
  new to `BeastLook`: `CurlTail`, `Spot`, and the goat's two below — null for the sheep, the cow's painter untouched.
- **Hens** their own small painter (`DrawAHen`): a round body, a dark tail fan, the wing's shade, a red comb and wattle, a beak,
  yellow legs, the head dipping to peck as they wander — **russet, white or speckled grey** by the head.
- **Goats** lean and long-legged (leg 0.13, 1.7× the sheep's), a smooth coat, **horns swept back, a beard, the short tail up** —
  **tan, white or dark** by the head (the dark goat's beard pale).
- Their places are the sim's own (`HerdScatter`), as the cows' and sheep's: ⚠️ **pigs stand on any tile of the barn's pasture**
  though only its wooded tiles feed them (`farmyard.md §5`) — the view does not move them into the trees (passed over: pigs
  drawn only on wooded tiles, which would be the view deciding where the sim's beasts are, and under the canopy unseen; a seam
  for the systems lane if Joe wants it, §5).
- ⭐ **A pig is told by its meat good since A551** (`FarmBeastOf`, `FarmyardStandIn`: `MeatGood: Pork`, not `Grazes: Wood`): D1339
  lets pigs graze any pasture, grass or wood (Joe, 2026-12-20: *"pigs can graze in open pastures or woods"*), and drops
  `grazes: Wood` from the shipped pig row — on the woods column every pig was drawn as a cow. Pork is the one column only a pig
  has; still the row's column, never its id. The arms keep their order (pig, goat, hen).

### 2.2 By age

The sim keeps no ages: a herd kept over winter is its stock, and **every head above `WinterStock` is this year's** (the cull takes
the last heads first). So for a kind slaughtered in autumn the heads above the stock are drawn young — **0.55 of grown in spring,
0.8 in summer, grown by autumn** (`GrownShare`): **piglets** a small pig, **chicks** a yellow ball of down with no comb or tail
(under 0.7). Cattle, sheep and goats (kept whole) are drawn grown, as before. Passed over: a fixed share of every herd young
(not the sim's), and lambs for the goats (no winter stock to tell them by).

### 2.3 The herdsman

- **Feeding the hens** (`TendingTheHerd`, a laying kind, spring and summer — the card's *"gathering the eggs"*): a **basket of
  grain** in the crook's place, the sower's reach and toss (`FarmPhraseOf` → the farmer's `Sowing` phrase), standing among the
  hens. Passed over: stooping to gather eggs (a third pose for one word of the card; the toss reads at play zoom, a stoop did not).
- **At the slaughter** (`Culling`, a kind slaughtered in autumn, autumn and winter): **a linen apron and a basket of salt**, the
  same reach and toss — the salting of the pork, not the killing. Passed over: a knife or an axe raised over a beast (`§1`'s no
  combat, and Joe's meditative pace: the slaughter is shown by its work, not its blow). A cattle or goat cull keeps the old pose; a
  child never takes either.

### 2.4 The barn's yard — the sty and the coop on the barn's shape

The barn keeps its picture (7F made no coop or sty buildings, and `farmyard.md §8` asks for them *"on the barn's shape"*); its
yard strip takes the kind, at the strip's far end from the stock, in the trough's place (all of it painted since A649, `awaiting-paint.md §8`):

- **Pigs — a sty:** a muddy pen (`#8c7458`) with a board lean-to, its own trough, and wattle hurdles round with a gap for a gate;
  while pork waits in the buffer, **salt barrels** (the first open, a joint in its salt) where the fleeces stand for sheep.
- **Hens — a coop:** a small thatched house on legs with a ladder down to a trodden run scattered with grain; while eggs or
  chicken wait, **egg baskets** lined with straw.
- **Goats — a hay rack** beside the trough.
- Cattle and sheep: as before (the trough, the fleeces).

Passed over: the coop and the sty as buildings of their own (the sim has none; a picture of a building that is not there), and
the barn's roof re-drawn per kind (the barn is one building whatever it keeps; its yard says what).

### 2.5 Carried and piled

- **Pork** a ham on the shoulder — the pale rind, the hock and the twine; **chicken** a brace of two dressed birds hung by the
  legs from the shoulder (pale, plucked — beside 7E's brace of wildfowl, 18% apart, the closest pair); **eggs** a straw-lined
  basket of six, cream and brown, held in front (never on the shoulder).
- **Piled** the same: hams with rind, hock and twine; dressed birds in pairs with their drumsticks; eggs in baskets.
- The goods' colours in `GoodsPalette` stay (they are the icons' own colours now).

### 2.6 Icons

Six woodcut icons in the Photoshop pipeline (`head.jsx` + the set + `tail.jsx`), 80 px masters, mipmapped: **pork** a ham with
its rind and hock, **chicken** a dressed bird, **eggs** a basket of eggs; **pig**, **hen** and **goat** side-on for the Beasts
tab. Drawn twice: the chicken's wing first read as a hole (taken off, a crease drawn in), the pig's curl was invisible (thickened).

## 3. The picks — ✅ all as recommended, under Joe's overnight word, his to overrule

| # | Pick | Passed over |
|---|---|---|
| 1 | Pigs pink, one in three spotted; hens three plumages; goats three coats | one colour a kind; spotted pigs a breed of their own |
| 2 | Beasts where the sim scatters them, pigs on open grass too | pigs drawn only on wooded tiles |
| 3 | This year's young by the winter stock: piglets and chicks in spring, grown by autumn | a fixed share young; no young |
| 4 | Feeding the hens: a basket of grain, the sower's toss | stooping to gather the eggs |
| 5 | The slaughter: a linen apron and salt, the same toss | a knife or axe over a beast |
| 6 | The sty and the coop in the barn's yard; the goats' hay rack | coop and sty as buildings; the barn redrawn per kind |
| 7 | Pork a ham, chicken a brace of dressed birds, eggs a basket | pork and chicken as meat's joint |
| 8 | Six woodcut icons | the stand-in colours |

## 4. The build (A506, as built)

- `VillageMap.Farmyard.cs` (new): `FarmBeastOf`, `GrownShare`, `Young`, the three looks (`Pig`, `SpottedPig`, `Goat`, `PigOf`,
  `GoatOf`, `HenPlumageOf`), `DrawAFarmyardBeast` and `DrawAHen`; `FarmWorkOf`, `FarmWorkAt` and `FarmPhraseOf`.
- `VillageMap.Beasts.cs`: `BeastLook` gains `CurlTail`, `Spot`, `Horns` and `Beard`, drawn by `DrawTheLook` when set.
- `VillageMap.cs` (`DrawTheHerds`): a farmyard kind drawn by its look, grown by `GrownShare` against the winter stock; the
  stand-in's discs kept for watercolour-off, as the cows' and sheep's.
- `PersonPainter.cs`: `FigureKey.Farm` (`FarmWork`: none, hens, slaughter), the basket's contents (`Who.Holds`), the apron; the
  carried ham, brace and egg basket. `VillageMap.People.cs`: the key's farm work for an adult herdsman, and its phrase.
- `VillageMap.Yards.cs`: `YardState.Herd`, the sty, the coop, the hay rack, the salt barrels and egg baskets
  (`FarmyardYardOf`, `FarmyardStock`). `VillageMap.Piles.cs`: hams, dressed birds, egg baskets.
- `Main.UiIconsProbe.cs`: the six off `ArtAwaited`. ⭐ **`Main.PostWindow.cs`, a bug found:** the Beasts tab looked a kind's
  picture up by its plural (*"pigs"*) where the files and the probe use its name (*"pig"*) — cattle and sheep are the same in both,
  so it showed only once 7F's kinds came; it asks by name now, and `post:` checks every tile wears its own kind's picture.
- View files outside the art table, at the overnight word, listed for his review: `VillageMap.cs`, `VillageMap.Beasts.cs`,
  `VillageMap.People.cs`, `VillageMap.Yards.cs`, `VillageMap.Piles.cs`, `VillageMap.PeopleProbe.cs`, `PersonPainter.cs`,
  `GoodsPalette.cs` (a comment), `Main.PostWindow.cs`, `Main.Trade.cs`, `Main.UiIconsProbe.cs`; new `VillageMap.Farmyard.cs`,
  `VillageMap.FarmyardProbe.cs`.

## 5. Seams for the systems lane (not drawn here)

- ~~Pigs feed only on wooded tiles but are scattered over the whole pasture (§2.1).~~ Answered by D1339: pigs graze any pasture,
  grass or wood, so the shipped pig is fed where it is drawn (a mod's row may still say `grazes: Wood`).
- The slaughter stands on the barn's tile (the cull's errand is the barn), so the herdsman salting is drawn over the barn's roof.

## 6. The probe — `farmyard:` (`VillageMap.FarmyardProbe.cs`, on the people's line after `wild game:`)

Every expectation named from this spec: each kind drawn as itself by its row, and its watercolour-off disc by the same columns
(A551: the pig by its pork); the pig low and pink with snout and curl (no tusk or
crest), paler than the boar; about one in three spotted (978 of 3,000); the goat long-legged, horned, bearded, tail up, three coats;
the sheep and boar without the new parts; three hen plumages; `GrownShare` and `Young` as §2.2; `FarmWorkOf` as §2.3 (and none for
cattle, goats, a summer cull or a child); the phrase the sower's; three pictures, reach and toss two; the apron counted as light
pixels against the hens' feeding (287) — **⚠️ the painter shades every colour, so the probe counts light pixels, never an exact
colour**; carried shapes each apart from the others and from meat, boar, wildfowl, rabbit, produce and nuts (closest chicken and
wildfowl, 18%); the ham's rind 26 light px over meat's; the piles' parts; the yard's sty, coop and rack by kind, nothing new for
cattle or sheep, no barrels or baskets with an empty buffer. `post:` checks the Beasts tab's pictures, `ui icons:` the six icons.
**Red-checked** (A506): 30 guards, all seen red; A551's two (the pig by its pork, in `FarmBeastOf` and the disc), seen red on
the pig slice's data (D1339). Nothing is drawn headless (D340): the pasture, the yard and the figures at work
are the window's proof.

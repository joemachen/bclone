# Spec: Warm clothing — W10: sheep, shearing, wool and the wool coat

> **Status: ✅ W10 DONE — BUILT, PLAYED, MERGED INTO `main` AND PUSHED (D1036–D1068): sheep, wool and the wool coat merged at
> D1045, sheep at the post at D1052, both pushed at D1053; his play notes merged at D1062 and shearing at the fold at D1067,
> both pushed at D1068.** *(Read "📏📝 MEASURED AND SPECCED" as this line's head, and "NOT PUSHED" at D1062 and D1067, until
> D1220, Phase 6's gate.)* **History:** 📏📝 MEASURED AND SPECCED (D1037, 2026-12-04) ON `slice/w10-warm-clothing` (claimed D1036, cut from `main` at
> `6bd5c7a7`); ✅ JOE'S TEN CALLS ALL AS RECOMMENDED (D1038, 2026-12-04, *"All as recommended"*, typed in this session); ✅ BUILT, ALL SIX STEPS OF §7 (D1039: the barn's kind, the sheep row; D1040: the boats per kind, the barn's ask; D1041: shearing, wool, mutton; D1042: the wool coat and the tailor's second recipe; D1043: hidden until the first sheep, the cards' words, the stand-ins, the probe's line; D1044: measured on his saves, the herdsman carries his barn's buffer, the boat says why, a labelled save) — ⭐ MERGED INTO `main` AT JOE'S WORD (D1045, *"Merge W10"*, `525dd2e8`); ⭐ HIS CALL AFTER THE MEASURE (D1046, §11): SHEEP BY CHANCE ON ANY BOAT, BOUGHT AT THE POST — ✅ BUILT, ALL FOUR STEPS OF §11.3 (D1047–D1050), ON `slice/w10-sheep-at-the-post`, AND THE TIED-UP SALE (D1051); MERGED INTO `main` AT HIS WORD (D1052, `309d7225`); PUSHED (D1053).; HIS W10 PLAY NOTES (D1056, §12) ON `slice/w10-play-notes`: ✅ HIS FOUR CALLS (D1057) — THE TAILOR'S *Sews:* DROPDOWN, LEATHER · WOOL, NO AUTO, LEATHER BY DEFAULT (OVERTURNS CALL 7); A FULL PASTURE KEPT AS IT IS; SHEARING WHERE EACH SHEEP GRAZES; THE HERDSMAN TENDING — ✅ STEP 1 BUILT (D1058, the tailor's pick); ✅ STEP 2 BUILT (D1059, shearing out where each sheep grazes, across the pasture in strips, §12.6); ✅ STEP 3 BUILT (D1060, the herdsman tends his herd between rests); ✅ STEP 4 (D1061: checked, its one golden proven by ablation, a labelled save) — ⭐ MERGED INTO `main` AT HIS WORD (D1062, *"Played it, merge"*; PUSHED); A404's sheep at a time paused until the art lane re-keys it on `IsShorn` (*"Merge, pause the slimming"*); ✅ §13.3, SHEARING AT THE FOLD — THE SYSTEMS HALF, BUILT ON `slice/shear-at-the-fold` (D1063–D1064), ⭐ MERGED INTO `main` AT HIS WORD WITH §12.7 AND §12.8 (D1067, 2026-12-05, *"Played it, merge"*, `5b3486bf`; PUSHED); §13.4 THE ART LANE'S; ✅ §12.7, JOE'S TENDING PICK — THE HERDSMAN STAYS OUT WITH THE FLOCK (D1065), ON THE SAME SLICE; ✅ §12.8, HIS PLAY OF THE FOLD — THE FULL PASTURE'S LAMB NO LONGER BLINKS, AND THE SHEARING'S HANDS KEPT FROM HOUSEHOLD ERRANDS (D1066), ON THE SAME SLICE.** *(Read "STEPS 3–4 NOT YET" until D1061.)* *(Read "⏸️ … FOUR CALLS HIS … NOTHING BUILT" until D1057.)* *(Read "⏸️ JOE'S CALLS (§9) OPEN — NOTHING BUILT" until D1038.)* Owner: Joe + Claude Code. Format per `METHODOLOGY.md §2`. The
> instrument is `tools/harness/ZzWool.cs` (§4), run on copies of his saves (`cp -rp`).
>
> Neighbours: `systems-complete.md §5.1` (W10's row), DESIGN §4 Phase 6 (*Warm clothing*), `clothing.md` (the leather coat, D659–
> D667, D691, D697, D767), `livestock.md` (the herd, the barn and the fenced pasture, D588–D610, D647), `trade.md` (the boat and
> the post's order for animals, D586–D595), `batch-trade.md` (W1, the tailor as a row), `phase7-content.md` §4 (7F, the farmyard,
> on this shape) and §8 (the seven rows sent here), `morale.md §13.1` (a cold winter, contentment's cause), `health.md §7.11`
> (W6's lesson: a system's signs hidden until it first matters).
>
> *(Read "not pushed" until D1282: every commit above is on `origin/main`, which reached `9d170821` on 2026-12-17.)*

## 0. Joe's words

- D723, 2026-11-09: *"I want to see fewer to none going in to get warm lines in a properly clothed village (in a later phase)"*;
  *"we plan to include sheep and other livestock eventually"*.
- D776 / D789: warm clothing is Phase 6's (W10), *"All as recommended"*.
- D61: *"I don't want animals available to the user until they trade for it."*
- 2026-12-04, in the coordinator's session: *"W10 and start the art lane on sheep and coats"*.

## 1. Goal

A **second herd** — sheep, on a barn and its pasture, as cattle are kept — that is **shorn once a year**, and a **wool coat** sewn
at the tailor's shop from the fleeces that **keeps the winter out entirely**: no chill outdoors, none under a fireless roof
(D723). What the player reads: the *"… is dangerously cold … going in to get warm"* lines thin to nothing in a village whose
grown-ups wear wool — the reward for a well-kept flock, late in a village's life.

And the herd built so that a third kind of animal (7F: pigs, hens, goats) is **a row**, not a restructuring.

## 2. Pillars, and what would break them

- **§1.1 legibility.** Two herds and two coats must read apart without a tooltip — on the map (sheep are not cattle), on the
  person (wool is not leather), and in every sentence (*"… in a wool coat"*). Nothing invisible multiplies anything: the coat
  stops the chill or it does not.
- **§1.2 meditative pace.** No *"shear the sheep"* button. Shearing is the herdsman's own summer work, through the quota, as the
  hay and the cull are. The player decides **which kind a barn keeps** and **how much pasture to give it**, and nothing else.
- **§1.4 people, not spreadsheets.** The payoff is a sentence about a person that stops being said, and the cost is a person's
  summer (the herdsman's).
- **§0.1 cozy but challenging.** ⚠️ **What would break it:** a coat that makes firewood pointless. D723 answered it — *children
  wear no coat, so a family still needs its hearth* — and D767 has since put children in coats from five. §5.5 keeps D723's
  reason with the wool coat cut for grown bodies only (call 6). And winter work stays bounded by the stock limits (D533): the
  gain is the lines gone, never more output.
- **§1.3 no combat.** The cull is husbandry, resolved at the barn, nothing depicted — as for cattle.

## 3. What is already true (read off the code, `main` at `6bd5c7a7`)

| What | Where | What W10 does with it |
|---|---|---|
| **A kind of animal is a row** — `AnimalRow` (id, name, plural, pasture tiles a head, hay a winter day, head-days to a birth, meat and leather a cull, trade worth) | `World/Region.cs`, `SimConfig.Animals` (one row: `cattle`) | Sheep are row 1. **But every reader takes `Config.Animals[0]`** — `PastureFor`, `HerdWantsFeeding`, `TendTheHerds`, `CullABeast`, `HayOneHeadEatsAWinter`, `HeadOneHerdsmanKeeps`, the boat's ask and cargo, the barn's sentence. W10 makes each read **the barn's kind** — the real work of "a second species", and what makes 7F a row. |
| The herd lives on the barn: `HerdHead`, `HerdGrowth`, `HayPutOut`, `HayCutThisYear` | `Workplace`, `SimWorld.Herd.cs` | One herd a barn, so a barn gets **a kind** (`HerdKind`). |
| Animals come **only by boat**, at the post's order *"buy up to M head"* across all herds (`TradeBuyHead`), landed barn by barn up to each pasture's room | `SimWorld.Boat.cs` (D595) | Per kind: a neighbour keeps head **of each kind** it makes; a boat brings each kind to the barns that keep it. |
| The barn is learned **with the trading post, once the town hall stands** (D588) | `SimWorld.WhyNotYet` | Unchanged (call 1). |
| A coat is a good row with `CoatWinters`; `GoodsCatalog.CoatsBestFirst` sorts coats **by winters**; the fetch takes the best in reach | `Good.cs`, `BehaviorSystem.TryFetchACoat` | A coat row gains its **warmth** and **who may wear it**; best-first sorts by warmth, then winters. |
| A villager's coat is **days left only** — `Villager.CoatDays`, nothing about which coat | `Villager.cs`, hashed sparsely (tag 8) | A villager gains **which coat** (`CoatGood`), sparse — leather is the default, so nothing moves. |
| The chill: open ground 15 days to the threshold, a fireless roof 25 (a home tier's own), a fire thaws; a coat makes open ground a roof's rate | `HearthSystem.ChillTheUnsheltered` | The wool coat's arm: **nought outdoors and under a roof**; a fire still thaws. |
| The tailor's shop is W1's batch row: **2 leather → 1 clothing**; demand `ClothingWanted` (the uncoated from five, and a year's wear); learned at **50 leather** ever held | `SimConfig` batch rows, `LabourQuota.ClothingWanted`, `clothing.md §3.6` | Wool becomes its second recipe (§5.5). No weaver, no cloth (call 7). |
| ⚠️ **D767: coats from age five** (`coat_from_age` 5; `adult_age` is **12** in the shipped data) | `SimConfig.CoatAge` | W10's row still says *"children still coatless (D659)"* — **stale since D767**; call 6 decides who wears wool. |
| The upriver neighbour (the hills) and the overland one each keep **6 cattle**; upriver makes clothing (25) | `SimConfig.Neighbours` | D587's rule — the neighbours make every good the game has — so sheep, wool and wool coats join a neighbour's row (§5.7). |

## 4. Measured — `tools/harness/ZzWool.cs` (D1037)

Copies of all 222 of his save folders, the newest save of each, lived-in only (Year 2+, 5 people+): **53 open**, 70 older
formats refused as the game refuses them. *(A save folder is a name: several are the same village saved again — most of the
twelve with a town hall are Hollowmere at Year 84–85.)*

### 4.1 What his villages hold

- **The tailor's shop is known in 29 of 53** (Year 17 onward; the 24 without are Year 2–19). Where it stands, **870 of 1,056
  adults (82 %) and 231 of 291 children of five to eleven (79 %) wear a coat** — D666's generosity holding.
- **Households** in the tailor villages: 439; **254 (58 %) have a child under twelve**, **135 (31 %) a child under five**.
- **The town hall stands in 12 of 53**, every one past Year 65. Each has **one barn, a pasture of 64–76 tiles, fenced** — and
  **no head, no hay**. Boats have come (2–18 each).

### 4.2 ⭐ The finding: his barns stand fenced and empty

In all twelve the post's order for animals is **unset**, while the neighbours hold **6 cattle each** to sell. He built the barn,
painted the pasture and paid for the fence — and the last step, *"set the trading post to buy some"*, lives on **another
building's** card. **In 441 of his audit logs (`logs/Kith-*.log`, the main and the play folders) no beast ever landed**; the
one line about cattle is the barn's own *"… a boat can bring cattle."* So the herd — the shape sheep will ride on — has never
been lived in his play. **If sheep come the way cattle do today, he will never see a wool coat.** Call 2 moves the ask onto
the barn.

### 4.3 What a wool coat would do — five years on from each save, four arms

Each arm the same 53 saves stepped five years: **base** as built; **leather** — every villager from five always in today's coat
(supply never short, posed); **wool** — every villager from five never chilled outdoors or under a fireless roof (D723's coat,
posed: the tick's chill taken back); **wool for adults** — the same from twelve, children of five to eleven in today's coat.
*Get-warm lines* are the moment `ChillTheUnsheltered` says *"… is going in to get warm"* (a villager's cold rising through the
break-off line); *cold winters* are contentment's (six or more cold days, `morale.md §13.1`).

| Arm | Get-warm lines (children 5–11) | Ticks going in to get warm | Cold days | Cold winters | Left the valley | Died (of cold) |
|---|---|---|---|---|---|---|
| base — as built | **2,385** (103) | 32,214 | 6,074 | 297 | 14 | 108 (0) |
| leather — every coat-age villager coated | 1,663 (34) | 21,111 | 4,445 | 180 | 10 | 103 (0) |
| **wool — everyone from five** | **0** | 439 | 198 | 8 | 7 | 102 (0) |
| **wool for adults, leather for children** | **31** (31) | 606 | 198 | 8 | 7 | 98 (0) |

- **Today about nine get-warm lines a village a winter** (2,385 ÷ 53 ÷ 5) — **sixteen** in the town-hall villages (958 ÷ 12 ÷ 5),
  the ones sheep would first reach — and **nobody dies of cold in any arm**. The wool coat is not a life-saver; it is the
  sentence Joe named, and contentment's cold winters (297 → 8), and half the leaving (14 → 7).
- **The supply is not the problem; the coat is.** Today's coat on everybody takes the lines down **30 %** (2,385 → 1,663); the
  wool coat takes them to **nought**. D723's reading holds.
- **Wool for adults only costs almost nothing:** 31 lines in five years across 53 villages, every one a child of five to eleven
  — a tenth of a line a village a winter — and children stay the reason a household keeps its fire (D723). **A fireless home
  chilled anybody** on 166 villager-ticks in the base arm across all 53 villages in five years, almost all of them young
  villages with no tailor: firewood rarely runs out in his play, so the hearth's job is the children's warmth and contentment's
  *lit hearth*, both kept.
- Starved (5–6) is one village that dies out in every arm.

## 5. The design — as recommended (each choice a call in §9)

### 5.1 A barn keeps one kind; the kind is a row (calls 3, 4)

- `AnimalRow` gains what sheep need beside cattle: **`fleece_per_head`** (a yearly yield, nought for cattle) and the goods its
  cull gives (`meat_per_head`, `leather_per_head`, **`fleece_on_cull`**) — and every reader of `Config.Animals[0]` reads **the
  barn's kind** instead. A new row needs no code: 7F's pigs, hens and goats bring their own *new* mechanics (pannage, eggs, milk —
  7F's spec), never a second herd system. ✅ **Kept (D1249, `farmyard.md`):** pigs, hens and goats are rows 2–4, their mechanics
  six columns on this row (`meat_good`, `grazes`, `grazes_steep`, `kept_over_winter_percent`, `lays`, `days_per_lay`) read by the
  same herd code; the barn's card offers *Keep: cattle · sheep · pigs · hens · goats*.
- **`Workplace.HerdKind`** — the barn's animal: picked on the barn's card while it holds no head (*Keep: cattle · sheep*); a barn
  with no pick and no head asks for nothing. A barn holding head that was never picked is **cattle** (every herd before W10).
- **One kind a barn**: a second barn for a second kind. Each barn's hay, hands, cull, room and sentence are its own kind's;
  `HeadOneHerdsmanKeeps` is per kind (**8 cattle, about 16 sheep** at a sheep's 1 hay a winter day).
- The barn's sentence says the kind: *"No sheep yet — 76 tiles of pasture for 38; the next boat from the hills with sheep
  brings them."*

### 5.2 How sheep come, and when they can first appear (calls 1, 2)

- **By boat, as cattle do (D61 stands).** The barn is learned with the trading post once the town hall stands (D588): Year 30–60
  in the milestone map; **past Year 65 in all twelve of his hall saves**. The first sheep land on the first boat **that carries
  sheep** after a barn asks — the hills' boat, ~~every two or three years~~ **every four to six** (D1044: a boat every two or three
  years, from one of the two river neighbours at random, and only the hills keep sheep). ⚠️ **And only if the post holds goods
  for sale the hills want** (D595: a boat is paid from what is left there to sell) — with the barn's ask alone, none of his
  twelve saves got a sheep in six years (D1044).
- ~~**⭐ The barn asks, not the post (call 2).**~~ **⛔ Superseded by §11 (D1046, Joe: sheep are bought by hand at the post).** A barn with a kind picked and **its fence standing** asks the boats to fill its
  pasture: each boat brings up to the pasture's room in that kind, as far as the post's credit (what the village has left there
  to sell) pays. The ask is the card's own row (*Ask the boats for sheep: on / off*), **on by default once the fence stands** —
  a fenced, empty pasture is the player saying what they want. ⚠️ The post's *"buy up to M head"* stays as it is, a cap across
  the cattle herds (the Phase Five golden sets it); the barn's row is the way the card points to.
- Nothing is bought unasked: the boat pays only from goods the player has put at the post for sale (D595's rule), and the log
  says what it took for them.

### 5.3 Shearing — a fleece a head a year (call 4)

- **Summer's first work at a sheep barn** (before the hay, as the cull comes first): while fewer head are shorn this year than
  stand (`Workplace.ShornThisYear`, a cursor reset at the year's turn, `HayCutThisYear`'s shape), a herdsman walks to the barn
  *(⛔ to the sheep, where it grazes, since D1059 — §12.6 step 2)* and shears (`VillagerState.Shearing`, appended), `shear_ticks` a head: **one fleece a head** into the barn's buffer, carried
  to a warehouse as the cull's leather is (D664's rules A–D reach wool unchanged).
- **A summer with nobody seated shears nothing** — that year's fleeces are lost, said on the card (*"nobody sheared the flock
  this summer"*). No beast dies of it.
- ~~A weaver, cloth, weaving~~ — the fleece **is** the wool (call 7).

### 5.4 Mutton — meat (call 4)

A sheep culled above the pasture's room gives **meat** (`meat_per_head` **300**, a third of a cow's 900) and its fleece; no hide.
**The kind is the good** (7E's rule, D1032): mutton is meat in the larder and the diet's meat group, never a good of its own.

### 5.5 The wool coat (calls 5, 6, 7)

- **A second coat row**, `Goods.WoolCoat`: **3 fleeces a coat** at the tailor's shop, lasts **3 winters** (leather's),
  a material in the warehouse as clothing is, starting limit **50** (D697).
- **Its warmth (D723, as written): no chill outdoors and none under a fireless roof**; a fire still thaws. A coat row carries
  **`coat_warmth`**: 1 = *a roof you wear* (leather, unchanged — the first coat stays as it is), 2 = *keeps the cold out* (wool).
  `CoatsBestFirst` sorts by warmth, then winters.
- **⭐ Cut for a grown body (call 6):** a coat row carries **`worn_from_age`** — leather `coat_from_age` (5, D767), wool
  `adult_age` (12). A child of five to eleven fetches leather; a grown villager fetches the warmest in reach. So a household
  with children still needs its hearth (D723's reason, kept), at a cost of a tenth of a get-warm line a village a winter (§4.3).
- **Worn out, then changed** — a villager in a leather coat wears it through and fetches wool next, never swaps early (a coat
  in a drawer wears no faster than one on a back, `clothing.md §3.3`).
- **The tailor sews the warmest coat a store in reach has a batch for, for whoever is short of one**: wool while grown villagers
  want wool coats and three fleeces lie in reach; leather for the children and whenever wool is short. **No weaver, no cloth,
  no player switch** — the card says which and why (*"sewing wool coats"* / *"sewing leather coats — no wool in reach"*). ⛔ **Overturned (D1057, §12.2): the shop sews the coat its
  card is set to — leather by default, wool when picked; no Auto. Built D1058.**
- **Learned with the first fleece.** The shop sews wool the day the village has first held a coat's worth (`WoolEverHeld` ≥ 3,
  `LeatherEverHeld`'s shape). The shop itself is still learned at 50 leather — every one of his hall villages is past 700.
- The warning sentence (D691) names the coat: *"… after 13 days in the cold, leather coat and all, …"*; a wool-coated grown
  villager is never on it.

### 5.6 What is hidden until it matters (call 8 — W6's lesson, D990)

Until the village's first sheep land (or a boat brings wool): **wool, the wool coat and shearing are nowhere** — not in the
stock limits, the goods lists, the tailor's card or the person's coat line. The barn's *Keep: cattle · sheep* row shows from the
barn's own unlock, because it is how sheep are asked for. Nothing of W10 shows in a fresh game before the town hall.

### 5.7 Trade rows (call 9)

The hills (upriver, by boat) keep **8 sheep** beside their 6 cattle, and make **wool (25)** and **wool coats (25)** — half the
starting limit, D594's size rule; D587's *"the three make every good the game has"*. A sheep's worth **100** (a third of a
cow's, by its carcass); wool **2**, a wool coat **8** (clothing's). So a boat can bring wool coats before a flock is kept — the
same rule leather coats ride today.

### 5.8 The numbers (each a dial in `data/sim.config.json`)

| Key | Value | Why |
|---|---|---|
| sheep `pasture_tiles_per_head` | **2** | Joe's *"Small Ruminants (Sheep, Goat) — 2 Tiles"* (`TECH-EXAMPLE.md §3`); a 76-tile pasture holds 38 |
| sheep `hay_per_head_per_winter_day` | **1** | Joe's *"Small animals (Sheep, Goats, Pigs) consume 1 Feed Unit/day"* |
| sheep `head_days_per_birth` | **120** | Joe's 45-day gestation, 1–2 lambs, 60 days to grow — about twice a cow's rate (240); a flock of 8 is about 14 a year on |
| sheep `meat_per_head` / `leather_per_head` / `fleece_on_cull` | **300 / 0 / 1** | a third of a cow's meat; a fleece, not a hide |
| sheep `fleece_per_head` | **1** a year | one shearing |
| sheep `trade_worth` | **100** | a third of a cow's 300 |
| `shear_ticks` | **1** a head | a flock one herdsman keeps (16) is four days of a summer |
| `wool_per_coat` | **3** | **one herdsman's flock (16) sews five coats a year — clothes 16 grown villagers** at three winters a coat; Joe's bar is one chain for ten adults (D666, *"comfortably"*) |
| wool coat `coat_winters` | **3** | leather's |
| wool coat `coat_warmth` / `worn_from_age` | **2 / adult_age** | calls 5, 6 |
| `wool_coat_unlock_wool` | **3** | a coat's worth — the first shearing |
| limits `wool` / `wool coat` | **50 / 50** | D697 |

Provisional until built and measured with the real code (§7 step 6); every one Joe's to move in play.

### 5.9 Determinism, the hash, saves, goldens

- **New state, all sparse** (D291's rule): `Workplace.HerdKind` (mixed only when not *unset*), `ShornThisYear`, `AskTheBoats`
  (and since D1059 `ShearFrontier`, under 0xA6, saved `shear_frontier`; D1058's `SewsCoat`, under 0xF5, saved `sews_coat`);
  `Villager.CoatGood` (only when not leather); `WoolEverHeld`; a neighbour's head **of kinds after cattle** under a new tag (cattle
  stay `NeighbourStock.Animals`, mixed as today). New goods `Wool` = 20, `WoolCoat` = 21, appended; sparse in every store.
- **Saves read tolerantly** (`HasValue`): no format bump; **his old saves open and play on** — his fenced Hollowmere barn offers
  *Keep: cattle · sheep* the day he loads it. No new game needed.
- **No golden should move**: none keeps a herd past what it does today, none holds wool, and leather's coat row is unchanged.
  If one moves, it is a bug until it is explained. *(Amended at build, D1040: a golden whose region wakes moves for the hills'
  flock, a new fact hashed — proved by ablation, the old value back with the hills' `MakesHerds` empty. The cattle cargo's salt
  is frozen at 20, so the wool good added in step 3 moves no cattle cargo. And at D1041: wool's starting limit (50) is hashed in every
  shipped village, as herbs' and ale's were (D697, D957) — the Phase Five, beds and fifty-year goldens moved for it, each proved by
  ablation. And at D1042, the same for the wool coat's limit (50) and the hills' wool coats.)*
- Once a day, never per tick (`TendTheHerds`'s beat); the shearing cursor is a counter, never a per-tile or per-head memory.

### 5.10 What it must not do

- Never a *"shear"* button, a herd to feed by hand, or a coat the player hands out.
- Never more winter output: the stock limits still decide winter work (D533).
- Never touch the leather coat's warmth, life or recipe (D723: *"the first coat stays as it is"*).
- Never a fresh game's opening: nothing before the town hall.

## 6. Tests (TDD, each red-checked and its reds counted, D326)

- **The kind is read everywhere** — a sheep barn's room, hay, growth, cull and sentence are sheep's; a cattle barn's are as
  before, to the number (`HerdTests` unchanged, green).
- **A barn's pick** — refused while it holds head; an unpicked barn with head is cattle; an unpicked empty barn asks nothing.
- **The boats** — a neighbour's sheep land only in sheep barns that ask, up to each pasture's room, paid from the post's credit;
  a barn whose fence is not standing asks nothing; the post's cattle cap unchanged.
- **Shearing** — a fleece a head once a summer, into the buffer; nobody seated, none, and the card says so; the cursor resets
  at the year's turn; never twice a year.
- **The cull** — mutton is meat, a fleece, no leather.
- **The coat** — a grown villager in wool: no chill outdoors, none under a fireless roof, thawed at a fire; in leather as today;
  a child of five to eleven never takes wool; best-first by warmth; worn through, then changed.
- **The tailor** — sews wool for the grown and leather for the children; leather when no three fleeces are in reach; learns
  wool at the first coat's worth.
- **Hidden until** — no wool line anywhere before the first sheep or wool.
- **Fingerprint and save** — a village with none of it hashes as before; save → load → hash equal with a sheep barn mid-shearing
  and a villager in wool; a save from before W10 opens with its barn unpicked and its herd cattle.
- **The shipped config** (METHODOLOGY §3) — a sheep barn on a shipped valley, fed through a winter, shorn in a summer, its wool
  sewn into coats a grown villager wears.

## 7. Build order (one step a commit) — after his answers

1. ✅ **Built (D1039).** The kind on the barn: `HerdKind`, every `Animals[0]` reader made the barn's kind's; sheep row; nothing moves for cattle.
2. ✅ **Built (D1040).** The boats per kind and the barn's ask.
3. ✅ **Built (D1041).** Shearing and the fleece; mutton.
4. ✅ **Built (D1042).** The wool coat: the row, warmth, who wears it, the fetch, the chill; the tailor's second recipe and its unlock.
5. ✅ **Built (D1043).** Hidden until; the cards' and the log's words; the stand-in pictures (§8) and the probe's line.
6. ✅ **Built (D1044).** 📏 Measured with the real code on his saves (`tools/harness/ZzWoolReal.cs`: his fenced barns set to
   sheep, with and without goods put for sale at the post) — sheep in 0 of 12 on the ask alone, 4 of 12 with goods for sale.
   Two fixes from it: the herdsman carries his barn's own buffer (the fleeces sat in the barn), and the boat says why it brought
   none the barns asked for. The labelled save `w10-sheep-ashbourne` (Year 69, 14 sheep, two grown in wool).

## 8. ⭐ What the art lane will draw (D774)

No new building and no new build-bar card: the barn keeps sheep. What the view keys on — ✅ **final as built (D1043)**; each
⏳ stand-in below is the systems lane's placeholder, there to be replaced:

1. **Sheep on the pasture** — beside today's cattle (`VillageMap.DrawTheHerds` → `DrawTheBeast`, A298's side-on cow), so the two
   herds read apart at his play zooms, in summer, snow and at night. **Where each stands is the systems'** (`VillageMap.HerdSpots`,
   unchanged); the view asks the barn's kind: `Workplace.HerdKind` → `Config.Animals[kind].Name` (*"cattle"*, *"sheep"*). A third
   kind (7F) must be a third look, not a redesign. ⏳ **Stand-in (D1043):** `VillageMap.DrawASheep` — a round fleece of five
   circles and a dark face, drawn where `DrawTheHerds` finds `AnimalOf(barn).FleecePerHead > 0`; cattle are unchanged. ✅ **Built (A401, on `art`):** Joe's sheep A side-on, as the cows are (`VillageMap.Beasts.cs` `DrawTheLook` from a `BeastLook` row — 7F's pig and goat are rows); `DrawASheep` stays as the look with the watercolour tick off.
2. **Shorn and fleeced** *(⛔ since D1059 the view asks `SimWorld.IsShorn(barn, head)` — shorn across the pasture in strips, not
   the first that many; §12.5. ⏸️ A404's sheep at a time — the slimming and the fleece on the grass — PAUSED at the merge, D1062,
   Joe: *"Merge, pause the slimming"*: it took the first that many; the art lane re-keys it on `IsShorn` and brings it back)* — `Workplace.ShornThisYear` counts the flock shorn this year (the first that many of `HerdSpots`' order,
   from the shearing through the summer; by autumn they are fleeced again). Draw a shorn sheep only if it reads at play zoom.
   ⏳ **Stand-in:** in summer, the first `ShornThisYear` of them smaller and pinker (`ShornFleece`). ✅ **Built (A401):** shorn, slimmer, pale pink-buff with a stubble (`ShornSheep`). ✅ **A sheep at a time (A404, Joe's A403 pick on his play note *"too abrupt"*):** the heads under the shears — the next unshorn, one a herdsman in `Shearing` with his countdown running — slim from fleeced to shorn over that countdown (`ShornSoFar`: `WorkTicksFor` and alpha, eased; ~1.3 s at 1×), so the slimming meets `ShearAHead`'s count and nothing snaps; their fleece comes off onto the grass beside them, and the last three shorn keep theirs while the flock is being shorn and a herdsman works the barn (`FleeceLies`, `WhereTheFleeceLies`: beside where the sheep stood at the day's start, so it stays put). ⏳ A fleece on the grass *for a day* (A398) waits on a per-head shorn time from the sim. The shearer is looked up only while `ShearIsOwed` — the barn's few workers by id.
3. **Shearing** *(⛔ out on the pasture since D1059, §12.5)* — `VillagerState.Shearing`: the herdsman at the barn (where the cull happens today), *"shearing the sheep at barn
   1"*. A pose, or a fleece pile at the barn's door while the buffer holds wool — whichever reads. ✅ **Built (A401):** the fleeces laid out in the barn's yard while its herd's buffer holds wool, one a level (`VillageMap.Yards.cs` `Fleeces`; the barn on the map is its store, so the yard asks `HerdOfBarn`, an index rebuilt on `BuildingGeneration`); no pose (Joe, A398). ⏸️ **A pose picked (A403): stooped with shears while shearing, the crook while tending** — built only against the systems lane's herdsman walking out to the flock; today he shears at the barn, and a figure in the field would be a second him. 🔨 **Mocked (A407)** against `slice/w10-play-notes` in a scratch copy: both read; H2 needs the view to bring him the last of his walk early in the shearing's one tick, or he is drawn walking for all of it. ✅ **Joe: *"Yes, as shown"* (A408).** ✅ **Built on `art` (A409), unmerged:** H2 `Tool.Shears` on two beats (`ShearOpen`, `ShearSnip`), stooped `ShearStoop`, snipping in a 0.5 s phrase; H1 `TendingTheHerd` at work, the crook out; the beast at hand (`BeastAtHand`, from the barn's kept `FlockAtWork`) at his right hand, `ShepherdBeside`. ⭐ **His path (A410, Joe: *"they seem to teleport around the field"*):** he keeps the glide's stride and only its pace changes — slowing to a stop by `ShepherdArrives` (0.7) of the work's first tick (`ShepherdComes`), standing, and walking off by the same curve turned round (`ShepherdOn`); the beast comes from its grazing to him and goes back (`SheepComes`); the shears start once he stands (`SnipsFrom`). Noted once a tick (`NoteTheShepherds`). A409's `ComesIn` (him taken to the sheep, then dropped back) is gone. A404's slimming and fleeces on the grass back, keyed on the shearer's `WhereToShear` spot and the last three behind `ShearFrontier` (`LastShornOf`). The probe's `shearing:` line checks all of it.
4. **Wool** — `Goods.Wool` (20): its pile in the yard and the warehouse (`goods-on-the-ground.md`, `stock-piles.md`), its colour in
   `GoodsPalette` (D637's three-band rule, `tools/legibility/check.py`), its icon for the stock limits and the strip.
   ✅ **Wool `#b5ab98`, Joe's pick (A398, in D1044; the stand-in was `#a89c84`).** ⏳ **Stand-in:** the wool coat `#46557e` (woad) — both pass `check.py`; the icons
   `goods/wool` and `goods/wool-coats` are on the probe's `ArtAwaited` list (each keeps its chip until painted). ✅ **Built (A401):** both icons painted by the icon script (the fleece; coat B) and off `ArtAwaited`; wool's pile is rolled fleeces (`VillageMap.Piles.cs`), the wool coats folded and tied as the leather ones. ~~The wool coat's woad is still unpicked.~~ ✅ **The wool coat oatmeal `#b5aa94`, the coat's own cloth (Joe's pick, A403; built A404)** — `check.py` passes it by its ink edge as every good; it sits 1.1 ΔE from wool, knowingly: both icons are painted, so the colour shows only on the map, where the coats are folded bundles and the wool rolled fleeces.
5. **The wool coat** — `Goods.WoolCoat` (21) on the person: `Villager.CoatGood` (leather `Goods.Clothing`, or `Goods.WoolCoat`)
   with `CoatDays > 0`. ✅ `PersonKeyOf` takes the coat's kind: **`FigureKey.Wool`** (true only with `Coat`). Against
   today's leather cloak (`PersonPainter`, the pale fur collar) and a coatless villager, in winter, at his play zooms. **Children of
   five to eleven wear leather; only grown villagers wear wool** (call 6). Its icon for the goods lists. ⏳ **Stand-in:**
   `PersonPainter` hangs a wool coat 0.08 lower (`WoolDrop`) and gives it a collar of its own cloth, not the fur. ✅ **Built (A401):** Joe's look B — undyed oatmeal `#b5aa94`, a rolled collar of its own cloth, a knitted cap in the household's dye (`PersonPainter` `WoolCloth`, `WoolCap`); the drop is gone.
6. **The barn card's pick** — *Keep: cattle · sheep*: a small picture of each (the animal rows), and the card's ask row.
   ✅ Built as words (D1043, `Main.Cards.cs` `WriteTheHerdRows`): a toggle button an animal row's plural, the kept one pressed,
   the others locked while a herd stands; *The boats: Ask the boats for sheep: ON / off* and, while on, why it asks nothing. A
   picture on each button is the art lane's.
7. **No moment face** — the first sheep are the boat's own line in the log.

**A save to mock on:** none holds sheep yet. His `hollowmere-honey-harrow-82` (Year 85, 70 people) has a fenced 76-tile pasture
standing empty — the frame a flock of 38 would fill. ✅ **With sheep (D1044): `w10-sheep-ashbourne`** — Ashbourne, Day 1 Fall
Year 69, 14 sheep on the pasture, 3 wool coats in store, two grown villagers in wool.

## 9. ✅ Joe's calls — in plain words, each with a recommendation — ALL AS RECOMMENDED (D1038, *"All as recommended"*)

1. **When can sheep first appear?** **(A, recommended)** As cattle do: once the town hall stands, the barn and the trading post
   are learned, and a boat brings them — Year 30–60 in a typical village; every one of your villages with a hall is past 65. The
   wool coat is a late reward for a big, settled village, and D61 (*"not until they trade for it"*) stands. **(B)** Sooner: the
   barn learned with the tailor's shop (about Year 20–40 in your villages) and the first flock walked in by a drover from the
   hills, paid in goods — a new way for animals to come, and it reverses D588's *"the barn comes with the trading post"*.
2. **Who asks for the animals?** You built a barn, painted and fenced a pasture in every village that has one — and none ever got
   a beast, because the order lives on the trading post. **Recommended:** the barn asks for itself — *Ask the boats for sheep*
   on its own card, **on by default once its fence stands**; the boat pays only from what you have left at the post to sell.
   (Or: keep the order on the post, and the barn card points at it, as today.)
3. **One kind per barn?** **Recommended:** yes — pick *cattle* or *sheep* on the barn's card while it is empty; a second barn
   for the other. The pasture shows one kind, and pigs, hens and goats later are a third and fourth choice. (Or: one barn keeps
   both, each with its own room.)
4. **What does a sheep give?** **Recommended:** one fleece a year, shorn by the herdsman at the start of summer; when the flock
   outgrows its pasture, the extra is culled for **mutton, counted as meat** (a third of a cow), and its fleece — no hide. No sheep
   dies for want of shearing; a summer with no herdsman just loses that year's wool.
5. **What does the wool coat do?** **Recommended (your D723, as written):** nobody wearing one gets cold outdoors or under a roof
   with no fire; a fire still warms. Three fleeces a coat, three winters' wear. Measured on your saves: get-warm lines go from
   about **9 a village a winter (16 in your biggest villages) to none**; contentment's *cold winters* 297 → 8 in five years; half
   as many leave the valley. Nobody dies of cold today, so it saves warmth and contentment, not lives.
6. **Who wears wool?** **(A, recommended)** Grown villagers (twelve and up); children of five to eleven keep leather coats — so a
   household with children still needs its fire, your D723 reason, and it costs one get-warm line in ten villages a winter.
   **(B)** Everyone from five, as leather — then only households with a child under five (31 %) need a fire to stay warm.
7. **A weaver, cloth, weaving?** **Recommended:** none — the tailor sews wool as it sews leather, the warmest coat it has the
   stuff for, and its card says which and why. No new building, trade or good between the fleece and the coat.
8. **What's hidden until sheep arrive?** **Recommended:** wool, the wool coat and shearing appear nowhere — stock limits, goods
   lists, cards — until the first sheep land or a boat brings wool. The barn's *cattle · sheep* pick shows from the barn's unlock.
9. **Can a boat bring wool and wool coats?** **Recommended:** yes — the hills keep 8 sheep and make wool and wool coats, by the
   rule that the three neighbours make every good the game has (D587). A boat can sell you wool coats before you keep a flock.
10. **The names.** **Recommended:** the goods lists say *leather coats* and *wool coats* (today's *clothing* becomes *leather
    coats* on screen; nothing in a save changes).

## 10. The rows `phase7-content.md` §8 sent here — what this spec decides

| Row | Decided (as recommended, subject to §9) |
|---|---|
| Mutton | meat — a culled sheep gives 300 (call 4) |
| Wool | the fleece, a good (`Goods.Wool`), shorn once a year (call 4) |
| Cloth | none — the coat is sewn from wool (call 7) |
| Weaver (building) | none — the tailor's shop (call 7) |
| Weaver (profession) | none — the tailor (call 7) |
| Weaving | none — the tailor's sewing (call 7) |
| Warm clothing: Phase 6 or later | W10, this spec (D789 call 3) |

## 11. ⭐ Joe's call after the measure — sheep by chance, bought at the post (D1046)

**His words** (typed in the W10 session, 2026-12-04, to *"should setting the barn to sheep alone be enough to bring them?"*):
*"No. There should be a probability that they are available for purchase from a trade boat"* — and, to the two questions that
said it back: **by hand at the post** and **half the boats**.

**Why it came up (D1044):** with the barn's ask alone (§5.2, call 2), none of his twelve fenced-barn saves got a sheep in six
years — the boat is paid only from goods left for sale at the post, his posts held none the hills want, and only the hills'
boat carried sheep (every four to six years).

### 11.1 The design

1. **A chance on every boat.** An animal row gains **`boat_chance_percent`** (`AnimalRow.BoatChancePercent`): the chance a boat
   from a neighbour that keeps the kind carries some. **Sheep 50; cattle 100** (every boat from the hills, as today — Joe spoke
   of sheep only, and cattle's cargo must not move). Rolled per visit and kind, a pure function of the seed
   (`NameHash.BoatRoll(seed, visit, 3 + kind, 99) < chance`), inside `CargoOf` — derived, never hashed. A boat that rolls
   no sheep carries none, whatever its neighbour holds.
2. **Either river neighbour.** The lowlands (downriver) keep a flock as the hills do (`MakesHerds`: sheep 8), so a boat
   from either end of the river may carry sheep — about every **four to six years** at half the boats (a boat every two or
   three). No cattle, wool or wool coats for the lowlands: those stay the hills' (call 9 unchanged).
3. **Bought by hand at the post — the order per kind.** The post's standing order for beasts becomes one per kind: today's
   `TradeBuyHead` stays cattle's (its save key `trade_buy_head` and its hash unchanged, so Phase Five's posed order still
   reads); **`TradeBuyHeadOf(kind)` / `SetTradeBuyHead(head, kind)`** for the rest, saved as `trade_buy_heads_after_cattle` — `[kind, head]` pairs, absent with none (D1048) — and
   hashed sparsely (only when set). *Buy up to N sheep* fills the barns **picked for sheep**, up to their pastures' room, as far as
   the post's credit pays (D595 unchanged). ⛔ Refused with no barn picked for sheep that has a pasture — *"No barn keeps
   sheep — pick sheep on a barn's card, with its pasture painted, and a boat can bring them."* ⭐ **Since D1336** (Joe's
   Stonebridge: *"i set my barn to pigs, it wouldnt let me accept them"*) that sentence is only for no barn picked at all: a
   barn picked for the kind is named with what it lacks — *"Barn 1's pasture has no room for pigs — pigs root in woodland, 3
   wooded tiles a head, and it has 2: take the fence down, then paint it over trees."*, *"Barn 1 has no pasture — …"*, or
   *"Barn 1 keeps pigs but has fallen in — …"* (`WhyNoBarnTakes`).
4. **The barn's ask goes.** `Workplace.NotAskingTheBoats`, `AsksTheBoats`, `SetAskTheBoats`, `RoomAskedFor` and the card's
   *Ask the boats* row are taken out; an old save's `not_asking_the_boats` is ignored on load. Cattle come back to the post's
   order alone, as before W10. ⚠️ **An old save's fenced sheep barn stops buying** until he sets the order — said in the
   D-entry and to Joe.
5. **What he sees.**
   - **The post's window:** a row per kind — *cattle: buy up to N head*, *sheep: buy up to N head* — each a check and a number,
     today's cattle row's shape. The boat line already says what the boat in view carries (*"It carries … and 5 sheep"*).
   - **The boat's arrival line** (the passing banner's log line) says when it carries sheep: *"… to the trading post, with
     sheep aboard."*
   - **The barn card:** the ask row goes, and the card's status line is the pointer (`SayTheHerd`, D1048): an empty barn
     with no order says *"No sheep yet — … sheep come by boat, now and then — set an order for them at the trading post"*;
     with one, *"… the post's order asks for up to N, and the next boat from … with sheep brings them …"*. ⭐ Before a post
     can be built (a barn Tobin taught, no town hall yet) it names when one can be, never an order to place there: *"… sheep come by
     trade, once the town hall stands and a trading post is built on the river."* (D1381).
   - **The boat's words when it buys none** (D1044's line) name **the post's order**, not the barns: *"the post's order asked
     for sheep, but …"*.
6. **What it must not do.** No sheep bought unordered; no cattle cargo moved (cattle at 100 skip the roll); no beast landed in
   a barn of another kind; nothing per tick (the roll is read where the cargo is).

### 11.2 Tests (each red-checked, reds counted)

- Over many visits from a sheep-keeping neighbour, about half the boats carry sheep (between 35 and 65 of 100), and the same
  seed gives the same boats; a 0 chance carries none, 100 every one.
- Cattle's cargo is unchanged by the roll (the Phase Five golden moves only by the lowlands' flock, proven by ablation).
- A sheep order buys sheep into sheep barns up to their room and the credit; no order buys none even with an empty fenced sheep
  pasture; a cattle order never lands sheep, a sheep order never cattle.
- The order is refused with no sheep barn, and the refusal names the barn card.
- The sheep order saves and loads; an old save carrying `not_asking_the_boats` loads.
- The boat's no-trade line names the post's order (D1044's theory, re-pointed).

### 11.3 Build order (one step a commit)

1. ✅ **Built (D1047).** The chance and the lowlands' flock (`boat_chance_percent`, the roll in `CargoOf`); goldens proven by ablation.
2. ✅ **Built (D1048).** The order per kind; the barn's ask taken out (save, hash, words).
3. ✅ **Built (D1049).** The view: the post's rows, the barn card's pointer, the arrival line; the probe.
4. ✅ **Built (D1050).** Measured again on his saves (`ZzWoolReal`'s *click* is now the pick and the order): sheep in **8 of 12**
   in six years on his act alone (9 of 12 with goods put up for sale), against 0 of 12 on the barn's ask (D1044); no child in
   wool. The labelled save `w10-sheep-by-boat` (his Hollowmere, a boat from the lowlands with sheep aboard just in view, no
   order set). ⚠️ **A boat is in view two game-days — about nine seconds at 1× — before it ties up, and the order is read
   only then** (D595): §11.4.

### 11.4 ✅ Joe's call — when the order is read (D1050; chosen and built, D1051)

A boat comes into view two days before it ties up (`trade_boat_sail_days` 2; a day is 4 ticks, about five seconds at 1×), stays
ten, and settles the orders **the tick it ties up** (D595). So *"buy when you see sheep aboard"* works only paused, or with the
order set beforehand (it stands until changed — one setting buys from every boat that carries sheep).
**(A, recommended)** An order set while a boat is tied up buys from it too, any day of its ten. **(B)** Leave it: the order
stands, set it ahead.

✅ **Joe chose (A)** (D1051, typed in the session: *"Any day it's tied up"*). **The design:**
- **The boat remembers what is left aboard** once it ties up: `TradeBoat.HeadLeftAboard` (a head a kind) — what it carried less
  what the docking sale bought. New state: saved (`head_left_aboard`, absent before it docks and in a save from before D1051,
  so such a boat sells nothing more) and hashed while set.
- **An order set or raised while it is tied up buys from it at once** — `SetTradeBuyHead` while `BoatIsDocked`: up to the order
  less the head kept, the pastures' room and what is left aboard, as far as what is for sale at the post pays (the docking
  sale's own rule, D595), and the log and the window's verdict say what it left and took (*"The boat from Willowdale, tied up
  at the post, took 30 firewood and left 3 sheep."*) or why it left none. ⭐ **Every kind, cattle too** — one order shape in
  one row; cattle were never asked about, and say so in the D-entry.
- **The window's cargo line while it is tied up** names the beasts left aboard, not a fresh roll.
- ⛔ Nothing changes before it ties up (the order waits for the docking sale) or after it leaves.
- ✅ **Built (D1051)** — `SimWorld.Boat.cs` `BuyFromTheTiedUpBoat`; tests `SheepOrderTests` *Tied up*. ⚠️ The window's **goods**
  line while tied up still rolls the next visit's cargo (`CargoOf` reads `BoatsEverCame`, already counted at docking) — older
  than W10, not touched here; HANDOFF names it.

## 12. ✅ Joe's W10 play notes (2026-12-05, D1056; his calls D1057) — the tailor's pick, a full pasture, the herdsman among the flock

**His words** (typed in the coordinator's session, 2026-12-05): *"tailor needs to use wool to make clothes / clothing type
drop-down for tailor building / wool, leather"*; *"what happens to the sheep "born" after a barn's ground's volume limit is met?
i.e, if the limit is 32, then what happens to the sheep born after that? immediately culled for mutton?"*; *"the herdsmen should
'tend' their livestock ... i havent seen any workers in the sheep field .. i think they just go to the bulding and the sheep in
the field magically become shorn. that shearing needs a transition too - it is too abrupt."* The shearing's transition on screen
is the art lane's (A401's branch); where the herdsman is, and what the view can read, is this section's.

### 12.1 What his play shows — read off his game log, not guessed

His Ashbourne (`ashbourne-larch-heath-28`, Summer Year 69 to Spring Year 70, played in the art worktree on 2026-12-04,
`Kith-20261204-201414.log`): the tailor's two, Sageryn and Valmar, sewed **20 wool coats and 9 leather** — wool through the
summer, leather in the spring for the children. **The shop does use wool.** What it lacks is a way to see it and a way to
choose it: the only place the choice is said is a clause at the end of the card's status line (`SayWhichCoat`), and only
while somebody is at work there.

### 12.2 Note 1 — the tailor's *Sews:* dropdown (call 11)

✅ **Joe's call (D1057), typed in the session:** *"if tailor gets an auto, then smithy needs an auto and any other production
building with different tiers of output needs an auto"* — told that only the tailor and the smithy have tiers today, and asked
what each should start on: *"no auto."* Said back (two items, every shop starts on leather, old saves included, so his
Ashbourne's shop sews leather until he switches it; the smithy untouched): *"Yes, leather default"*. He agreed the two rules
below as written. **So: (B), no Auto — Leather coats · Wool coats, leather by default.** The (A) text below is kept as it was asked.
⚠️ **A rule for later:** Auto was refused for consistency's sake, not on its merits — a future building with tiers of output gets
the same plain pick, no Auto, unless he says otherwise.

⚠️ **This overturns call 7** (D1038, *"no player switch — the card says which and why"*). Said back to him before building.

- **(A, recommended)** A dropdown on the tailor's card, the smithy's *Forges:* and the farm's *Grows:* shape: **Auto** (today's
  choice, the default) · **Leather coats** · **Wool coats**. `Workplace.SewsCoat` (a coat good, or none for Auto), set through
  `SimWorld.SetSewsCoat`, saved and hashed only when not Auto — so every shop in every save sews as it does today until he
  picks. **Shown once wool is known** (call 8 kept): before the first sheep there is nothing to choose.
- **A shop set to one coat sews only that coat.** When that coat's stuff is not in reach, nobody wants one, or its limit is met,
  it waits, and the card says which (*"Sews wool coats — no wool in reach"*). Auto still falls back to leather.
- **Children of five to eleven wear leather only** (call 6, kept). A shop set to wool sews none for them: they fetch leather
  coats already in the stores, and a second shop on Auto or leather sews more. When children are short of leather and every
  shop is set to wool, the card says so.
- **(B)** The two items only, no Auto: every shop sews one coat, leather by default, and he sets each.

### 12.3 Note 2 — sheep born past the pasture's room (call 12) — the answer, from the code

`SimWorld.Herd.cs` — `GrazeAndGrow` (lines 367–393), `CullIsOwed` (229), `CullABeast` (399); `BehaviorSystem.Herd.cs`
`TryKeepTheHerd` (28):

- Each grazing day, spring to autumn, the flock gains growth equal to its head; **a lamb every 120 head-days** (a flock of 32 has
  one about every 3¾ days).
- At the pasture's room (32 sheep on 64 tiles) **one more is born — 33 — and then the flock stops**: its growth is held at one
  lamb's worth until the extra is gone. Never more than one over.
- **The herdsman's first work is the cull**, ahead of shearing and hay: he goes to the barn and culls one (`cull_ticks` 8, two
  days): **300 meat (mutton) and its fleece** into the barn's buffer, which he and the laborers carry to the stores. The next lamb
  comes the next day.
- **With nobody working the barn**, no cull: a sheep a day starves on the overgrazed ground until the flock fits, and the log
  says so.
- So **yes — culled for mutton, one at a time, as soon as the herdsman gets to it**. A full pasture of 32 gives about **24 sheep a
  year** for mutton (7,200 meat) and their 24 fleeces, beside the 32 shorn. His Ashbourne log shows the culls (ticks 33295, 33401,
  33471).
- **Recommended: keep it.** It is what makes a flock a meat source, it is Banished's rule, and the cull is said where it happens.
  **(B)** would be a pasture that stops lambing at its room — no mutton at all from a full flock.
- ✅ **Joe (D1057): *"Call 12 keep as is"*.** Nothing changes.
- *(Drawn since D1066, §12.8: the lamb born past the room waits in the barn for its cull — the pasture shows the flock it holds.
  The rule above is unchanged.)*

### 12.4 Note 3 — the herdsman among the flock (calls 13, 14)

Today a herdsman shears **at the barn** (`VillagerState.Shearing`, walked to `barn.Position`), `shear_ticks` 1 a head, so a flock
of 16 is shorn in about four days without anybody seen on the pasture; the view turns the first `ShornThisYear` of the flock
shorn as the count rises. He *is* on the pasture to cut hay and, in winter, to put it out — but by the time a summer's hay is in
he goes home.

- **Call 13 (A, recommended) — he shears each sheep where it grazes.** ⭐ **The sim owns where each head stands:**
  `SimWorld.HerdHomeTile(barn, head)` — the pasture tile the view already draws head *n* around (`VillageMap.HerdSpots`' scramble
  of the barn and the head's number), moved into the sim as the one copy; the view reads it, so **nothing on screen moves**. The
  herdsman walks to the next head to shear — head `ShornThisYear`, in the flock's order, the one the view draws next — shears it
  there (`shear_ticks`), and the count rises by one while he stands at that sheep. Then the next. The cull stays at the barn
  (§1.3: husbandry at the barn, nothing depicted). **Cost:** the walks between sheep — measured on his saves at build. **(B)** keep
  shearing at the barn; the art lane's transition alone.
- **Call 14 (A, recommended) — he tends the herd when its work is done.** *(⛔ As built (D1060), not in place of going home but
  after it: home to wait as before, and as the rest spell at home ends, out to a beast for a day, then home again — the
  farmer's tend-walk-rest (D511). Straight from the herd's branch cost his Ashbourne 13 fleeces; §12.6 step 3.)* Where he would otherwise go home to wait (no cull,
  shearing, feeding, hay or barn buffer, and no ground to tidy or harvest to help with — those still come first, so no work is
  lost), the herdsman walks out to a beast of his herd and tends it, `herd_tend_ticks` (4, a day), spring to autumn, cattle and
  sheep alike — *"tending the sheep at barn 1"*. `VillagerState.TendingTheHerd`, appended. It makes nothing and changes nothing
  of the herd's: the field reads as kept. Winter is already his on the pasture, putting the hay out. **(B)** no tending.
- ✅ **Joe (D1057): *"Call 13 agree"*, *"Call 14 agree"*** — both (A).

### 12.5 ⭐ What the art lane reads (the seam, with A401's branch)

*(As proposed (D1056), the head being shorn was head `ShornThisYear` and the view drew the first `ShornThisYear` shorn. ⛔ As
built (D1059), below: the flock's own numbering sent him anywhere on the pasture for the next sheep — measured, §12.6 step 2.)*

- **Where head *n* stands:** `SimWorld.HerdHomeTile(barn, n)`; the drift round it stays the view's (`HerdSpots`). Unchanged on
  screen — the view's scatter (`SimWorld.HerdScatter`, salt `HerdScatterSalt`) moved into the sim as the one copy, pinned by
  `ShearingTests.TheHerdsScatterIsTheViewsUnchanged`.
- **Which heads are drawn shorn:** `SimWorld.IsShorn(barn, n)` — per head, in summer. Once true it stays true until the year turns
  (`ShearingTests.NoShornSheepIsDrawnFleecedAgain`), so a transition keyed on it only ever runs fleeced → shorn. A lamb born behind
  the shearing is drawn shorn from birth (it is never sheared that year). `ShornThisYear` is still the count of fleeces.
- **Where the herdsman shears:** a villager of that barn in `VillagerState.Shearing` is bound for `ErrandX`, `ErrandY` —
  `SimWorld.WhereToShear(barn, n)`, the sheep's own tile or **a step from it** (in a strip of three rows he stands on the middle
  row, beside the sheep above and below). He is shearing while `ActionTicksRemaining > 0` there (`shear_ticks`, mastery may shorten
  it); the view's `_alpha` carries a fade across the tick. When it ends the next head in the order turns `IsShorn`. The head
  under his hands is the nearest not-yet-shorn head whose `WhereToShear` is his spot. ⚠️ With two at it, the one on the later
  sheep may finish first: the earlier sheep turns shorn a few ticks before its shearer is done — a head, a few ticks.
  *(Superseded at the fold, D1064, §13.3: `WhereToShear` is deleted; every head is shorn at `ShearingFold(barn)`.)*
- **Tending (D1060):** a villager in `VillagerState.TendingTheHerd` (appended) is bound for, then stands at, the tended head's
  home tile (`ErrandX`, `ErrandY` = `SimWorld.WhereToTend(barn, n)`), for `ActionTicksRemaining` (`herd_tend_ticks` 4, a day).
  No pose yet: `VillageMap.People.AtWork` does not list it, so the figure stands as one walking — the art lane's to pose (a
  crook, a hand on a fleece), or not.
- A fleece on the grass where one came off (his A398 pick) can key on the shearing ending at that tile — the view's to draw.

### 12.6 Build order (one step a commit) — after his answers

1. ✅ **Built (D1058).** The tailor's pick: `Workplace.SewsCoat` (null = leather; saved `sews_coat`, hashed under 0xF5 only when
   set), `SimWorld.SetSewsCoat` / `CoatSewnAt` / `CoatsSewnAt` / `BatchAt(hut)` (every reader that knows the hut asks the hut's
   batch, so two shops sew two coats); a shop on wool waits on no wool in reach, its limit, or every grown villager with one or
   one on the shelf; W10's own choice (`ChooseTheCoat`) taken out. The card's *Sews:* dropdown (shown once wool coats are
   learned) and the status clause (*"sewing wool coats"*, and the children's line when no shop sews leather); the probe checks
   the dropdown's items fit the card.
2. ✅ **Built (D1059).** `HerdHomeTile` in the sim, the view reading it (nothing moves); **shearing on the pasture, across it in
   strips.** The herdsman walks out to each sheep (`GoToShear`; the spot is his errand, so a broken-off walk goes back to it,
   never re-asked: re-asked, two hands each counting the other landed on one sheep). The order is `SimWorld.ShearKey` — strips
   of three map rows, each strip the other way from the last, down the strip and up the next column, then the head's number —
   and the barn keeps one cursor, `Workplace.ShearFrontier` (every head keyed below it is shorn; reset at the year's turn;
   saved, hashed sparse). Two hands take two sheep (`HeadToShear` skips the heads the barn's other shearers hold).
   **Measured** (`tools/harness/ZzShearField.cs`, the real code on copies of his five saves with sheep, a summer and a winter,
   against the tree before at `8a4d2d59`): **in the flock's own numbering**, his Ashbourne (`ashbourne-larch-heath-28`, 29 head
   at summer, full at 32, two hands) sheared **23 of 32** by the summer's end (32 at the barn) — every hand's summer spent
   walking, about five tiles a sheep; **in single rows**, 30 of 32; **in strips of three**, 32 by day 30; **standing on the
   strip's middle row** (built), **32 by day 20**. The others: `w10-sheep-ashbourne` 25 shorn, done day 22 (28, day 10 at the
   barn — three lambs born behind the shearing); `w10-art-shearing` 17, day 13 (17, day 9); `w10-art-shearing-a404` 15, day 18
   (17, day 11); Hollowmere's 3, day 12 (day 7). Hay in at autumn: three saves the same, Ashbourne 1653 (1728), Hollowmere's
   one hand 270 (324); every flock wintered with hay to spare (538–997 left at spring, 588–1035 before) and the same head at
   spring; no villager lost. **Two costs, both small:** shearing takes the summer's first half or two thirds where it took its
   first third; and **a lamb born behind the shearing gives no fleece that year** — on a growing flock 2–3 fewer (25 of 28, 15
   of 17); a full flock, whose lambs past room are culled, loses none. The herdsman is out among the flock for all of it, which
   is what Joe's note asked.
3. ✅ **Built (D1060).** Tending: `VillagerState.TendingTheHerd` (appended), `herd_tend_ticks` 4 (data; 0 switches it off),
   `SimWorld.WhereToTend`. ⭐ **The farmer's shape, not the first build's:** the first build sent him out from the herd's own
   branch, beast after beast, where he had gone home to wait — and on his Ashbourne the two hands sheared **19 of 32** (32
   without): always deciding again, a herdsman was the one in his household free every few ticks, and took its fetches, which
   come before any job — 102 of the summer's 238 hand-ticks. **As built**, he goes home to wait as before, and as a rest spell
   at home ends (where the farmer's tend is offered, D511) he walks out to a beast — picked by `HerdScatter` of his id and the
   tick (a plain sum fell in step with his walk-and-rest and sent him to one beast all summer) — stands a day, and goes home
   to rest again. Spring to autumn, cattle and sheep; never in winter (and a tend under way when winter turns is given up on
   arriving). The look only: nothing made, grown or learned (`SkillSystem.OutOnTheWork` false). Measured on copies of his
   five saves (summer and autumn, 480 hand-ticks a two-hand barn): tending **48, 134, 118** hand-ticks on three barns, under 2 %
   on his Ashbourne's (busy with culls, its fleeces and hay); Hollowmere's one hand none (its hay took the whole summer).
   Against tending off: shearing the same (Ashbourne 32 by day 21; 20 off), hay in at autumn the same, head at spring the
   same; villagers at spring 83 on Ashbourne against 85 off (the others the same) — the harness counts the living only, so whether
   that is two births fewer or two deaths more on a run that had diverged is not known; ⚠️ a played autumn is the check *(answered, D1061: births — 2 born against 4 with tending off; nobody died or left either way)*.
4. ✅ 📏 Measured on copies of his saves (the summer's shearing time, hay still in, nobody starved); a labelled save for his play.
   **Done (D1061):** steps 2 and 3's measures above, and the villagers counted born, died and left apart: nobody died or left on
   any of his saves, tending on or off. The posed Phase 5 golden moved with step 3 and is proven by ablation (`herd_tend_ticks`
   0 gives both hashes back exactly). The labelled save `w10-shear-in-the-field`, in his load list *Ashbourne — Spring, Year 70 · w10-shear-in-the-field*: his
   Ashbourne two days before summer, two herdsmen, 29 sheep — he watches the shearing go across the pasture in strips, then the
   tending until winter.

### 12.7 ✅ Joe's tending pick — staying out with the flock (D1065, 2026-12-05)

His pick, in the coordinator's session, from the three options measured after D1061 (tending fired **0** times in a year on the save
he played): *"stay out with the flock"*; in this session, *"ideally they stay out with the flock, but id like your recommendation
against the data"*; on the measures and the recommendation below, *"Yes, switch it on"*.

**The design (`herd_stays_out`, true in the data; false is D1060's shape):**
- With the herd's work done (no cull, no shearing, no hay to cut or feed, no buffer to carry), spring to autumn, the herdsman goes
  **beast to beast** — a `herd_tend_ticks` day at each, where it grazes (`WhereToTend`) — instead of walking home. The herd's work
  is asked first every time a tend ends, so a cull or the shearing takes him off it at once.
- **After a haul, back to the flock**, not home, spring to autumn — on his Ashbourne the walk home from the far store after each
  haul was most of the herdsmen's autumn, and no tend is offered on it.
- **His household's ordinary errands are kept off him while he is out** (a tend just ended: no fetch planned for him). Eating, the
  cold and an emergency restock of a house about to run dry are asked before any of this, wherever he stands (`ActOne`).
- He rests where he stands, as every worker does (`Rhythm`) — not a walk home to sleep. (The reading put to Joe first said "home to
  sleep"; that was wrong, and said so before his yes.)
- Winter is the hay's: no tend is set out on; one already standing at a beast when winter turns finishes its day.
- In a shearing summer he is at the fold (§13.3) until the flock is shorn, then out with them.

**📏 Measured on copies of his saves** (one year each, the herd barn's two hands, hand-ticks spring to autumn of ~718; the scratch
harness `ZzTendStates` and `tools/harness/ZzShearField.cs`), off → on:

| Save | Tending | Fleeces | Hay left at spring |
|---|---|---|---|
| Ashbourne (`ashbourne-larch-heath-28`) | 47 → **85** | 30 → 30 | 744 → 809 |
| `w10-art-shearing` | 25 → **188** | 17 → 17 | 940 → 1043 |
| `w10-sheep-ashbourne` | 99 → **135** | 26 → 26 | 790 → 694 |
| the A404 copy | 47 → 38 | 15 → 15 | 849 → 985 |
| Hollowmere (one hand) | 0 → 0 (hay takes his seasons) | 3 → 3 | 592 → 592 |

Nobody died or left on any save, no herd went short. ⚠️ One run a save, and the sim diverges after any change: the A404 copy's run
went another way (more culling, a spring of fetches). ⚠️ The herdsman's own fetches did not fall overall — he still takes the
household's errands at home and at the stores — so "kept off him while he is out" protects the tending, not the household's walk.
**Why it is modest on his Ashbourne:** its herdsmen's autumn is hauling the barn's meat, hides and wool to a store far from the
barn, and culling; a store near the barn would show far more of the flock. The first measure, without the haul's return, gave
Ashbourne only 47 → 57.

**Tests** (`HerdTendingTests`, each red-checked, D326 — 5 mutants, **11 reds and one aborted run**): `AHerdsmanStaysOutWithTheFlock`,
`HisHouseholdsErrandsAreNotHisWhileHeIsOut`, `AfterAHaulTheHerdsmanGoesBackToTheFlock`; `NobodyTendsTheHerdInWinter` widened to let a
tend under way finish its day; D1060's two pinned to `herd_stays_out` false. Mutants: no staying out 2; the errands not kept off 3;
the haul's return flipped to winter 3; the data false 3; ⛔ the winter check dropped — **the test host aborts on a stack overflow**
(set out, arrive at once, winter: decide, set out…): the winter check is load-bearing, not the look only. The posed Phase 5 golden
moved and is **proven by ablation** (`herd_stays_out` false gives both hashes back exactly).

### 12.8 ✅ Joe's play of the fold — the blinking lamb and the late shearing (D1066, 2026-12-05)

His note, after playing `w10-shear-at-the-fold` into a second year: *"i dont think its working properly. sheep are randomly
blinking out of and back into the game during shearing, they dont otherwise move."* Read off his saves
(`ashbourne-larch-heath-28`, the quicksave and three autosaves), tick by tick, before anything was built. On the two answers put
to him in plain words: *"Build both"*.

**1 · The blinking was the full pasture's lamb (§12.3), drawn.** At 32 on room for 32, a lamb is born and the herdsman culls it
within a day or few — head 32 → 33 → 32, six times in nine days of his second summer, always the same head (the 33rd) at the
same spot. The sim was steady: across the shearing no shorn head turned back and the count changed only at a birth or a cull.
**Built (the view only):** `VillageMap.HeadOnThePasture(head, pasture)` — a barn draws at most the head its pasture holds; the lamb
owed to the cull waits in the barn. The cull always takes the last head, so the drawn flock stands still. The probe's `herd:` line
checks it (nine on room for eight draw eight; a ninth head moves none of the other eight).
**"They don't otherwise move"** is the herd's old wander (D596: under a hundredth of a tile a tick, the head down grazing) — not
changed. The flock walking in to the fold is §13.4, the art lane's.

**2 · The shearing waited three weeks for a household errand.** In his second summer (Year 71) nothing was shorn until summer's
day 22, and 21 of 33 by autumn: both herdsmen had set off in spring's last days for a store across the valley (about 30 tiles
from their house, a dozen days or more a round trip at a tile a tick with the day's rests), one of them twice back to back. The
first summer went well only because they were free.
**Built:** `shear_errand_hold_days` (10 in the data; 0, the code's default, switches it off; a negative refused) — from that many
days before summer until the flock is shorn, a herdsman of a fleeced flock starts no household fetch
(`BehaviorSystem.KeptForTheShearing`, asked on the errand line beside D1065's `IsOutWithTheFlock`). A fetch already under way goes
on; the household's others fetch instead (the spare hand first, as ever); the hunger emergency (`TryEmergencyRestock`) is asked
before any of this, so a herdsman living alone still eats.
**And a D1065 bug on the way (found by this commit's tests):** a tend picked a beast standing where he cannot work (3 of 18 on the
tests' barn), gave up and walked home. It now goes on to the next head in the flock's numbering.

**📏 Measured** (`tools/harness/ZzShearField.cs` on copies of his saves; the hold 0 → 10):

| Save | Shorn by summer's day | Fleeces | Hay at spring |
|---|---|---|---|
| his played Year 71 (`ashbourne-larch-heath-28/autosave-2`) | not shorn → **18** | 21 → **32** | 677 → 706 |
| `w10-sheep-ashbourne` | 22 → **8** | 26 → 23 (its lambs born during a long shearing were shorn too; the whole flock both ways) | 694 → 659 |
| his first-year Ashbourne, `w10-shear-at-the-fold`, `w10-art-shearing`, the A404 copy, Hollowmere | unchanged | unchanged | unchanged |

Nobody died or left because of it (his Year 71 loses the same three villagers either way). ⚠️ **Day 18, not day 8**, on his Year 71:
one herdsman's fetch began *before* the hold's ten days and ran eleven days into summer, and at a full pasture the cull (two days,
`cull_ticks` 8) comes before the shearing about every four days (§12.3, *"keep as is"*) — the lone shearer was culling on about five of
the days he sheared. Neither is this commit's to change; both are said here.

**Tests** (`HerdTendingTests.TheShearingKeepsHimFromHisHouseholdsErrands`: the same village from the hold's first day to the flock
shorn, the hands' houses held at nine twentieths of their food — under the ordinary fetch's half, over the emergency's fifth; hold
off, fetches start in those days and the flock is never shorn; hold on, none). D1065's `HisHouseholdsErrandsAreNotHisWhileHeIsOut`
now counts a tend ending in the next beast's too — going on to the next beast, he leaves the flock less. **Red-checked** (D326):
8 sim mutants, **15 reds** (the hold never on 2; the spring days dropped 3; the shearing's days dropped 2; the validation 1; the
next-beast pick dropped 2; the errand line ignoring it 2); ⚠️ **two score zero and are kept, the zeros written down** — a hold of 0
that still held through the shearing (the hold-off run still found a spring fetch to count, so the test stays green), and the fleeced-
flock check (no test has a cattle barn in spring's last days). The view's 2 guards, red-checked through the probe: 1 each.
The posed Phase 5 golden moved with the next-beast pick and is **proven by ablation** (that pick out gives both hashes back exactly;
the hold and the drawn count move nothing there — its herd is cattle, and the view is not hashed).

## 13. ⏸️ Joe's pick (A411, 2026-12-05): shearing at the fold — ✅ HIS CALLS F1 A, F2 A (A412); ✅ §13.3 BUILT ON `slice/shear-at-the-fold` (D1063–D1064), ⭐ MERGED INTO `main` (D1067); ✅ §13.4 BUILT ON `art` (A413), ⭐ PLAYED AND MERGED INTO `main` AT JOE'S WORD (A414, *"merge"*, `2934467d`); ⬆️ PUSHED AT HIS WORD (A415)

*(Read "NOTHING BUILT" until D1064. This section was brought from `art` unchanged at D1063; only the heading and §13.3's "as built" are the systems lane's.)*

### 13.1 Why
Playing A409 and A410 on `w10-shear-in-the-field`: *"they seem to teleport around the field"*, then *"now its the reverse
problem, the sheep are sucked to the herdsman like a magnet"*; his question: *"would a different approach be easier? the sheep
are herded into a line and then shorn? or something more "realistic" to what herdspeople actually do?"* — and on the
recommendation, *"Yes, the fold"*.

**The cause, measured (A410):** two answers to *where is this sheep*. The sim sends the herdsman to `WhereToShear` — the middle
row of a three-row strip (D1059) — and the view draws each head up to `GrazeTiles` (0.9) from its `HerdHomeTile`, so the man and
his sheep are up to ~2 tiles apart. Moving him across the gap is a dash (A409: 30–102 px in one frame); moving the sheep is a
slide (A410). No easing fixes a gap; one place for both does.

**What herdspeople did:** the flock was gathered into a fold of hurdles on shearing day; the shearer stood at it, took one sheep
at a time, shore it stooped over it, and let it go back to the grass.

### 13.2 The design (as recommended; F1 and F2 are his)
- **The fold** (F1 A): hurdles put up on the barn's pasture, on the tile nearest the barn, while the flock is owed its shearing
  (`ShearIsOwed`), taken down when it is done. Nothing to place or pay for; seen only in a shearing summer.
- **The flock** (F2 A): every unshorn head is drawn in and around the fold, packed; the shorn graze free as today. View only —
  the sim tracks no beast (D592, D596); `IsShorn` already says which.
- **The herdsman** stands at the fold's gate and does not walk between heads; two hands stand side by side. H2 as built (A409):
  stooped, the shears in two beats.
- **Each head** walks out of the fold to him — legs going, facing him, a step or two, at a sheep's pace — slims under the shears
  (A404's look, `SnipsFrom` once he has it), and walks off to graze. Its fleece is laid by the fold; the last three shorn lie
  there (`LastShornOf`).
- **Tending (H1)** keeps the field: he walks out to a beast on its own tile (D1060). Its gap is smaller (≤ 0.9 tile); that
  beast's drift eases still while he stands at it. Rare in play today (the systems lane's measure).

### 13.3 The seam — the systems lane (D-numbers, its own slice)
- `WhereToShear(barn, head)` → the fold's tile, one per barn (the pasture tile nearest the barn's door), for every head; the
  shearing's order by the frontier as now, the strips (D1059) retired. No walking between heads: the summer's shearing goes
  faster than the strips' 32 by day 20 on his Ashbourne — measured, not assumed.
- The fold's tile is a read the view can ask (`ShearingFold(barn)`), so both draw from one answer.
- Goldens: the shear walk changes, so the posed shearing golden moves — proven by ablation, as D1061's was.

**✅ As built (D1064, on `slice/shear-at-the-fold`):**
- **`SimWorld.ShearingFold(barn)`** — the barn's own workable pasture tile nearest the barn, by the walk's ruler from its middle: the
  very tile the winter's hay goes out on (`WhereTheHayGoesOut`, D623). The barn has no door (D624), so "nearest the barn's door" is
  read as nearest the barn. Null with no workable pasture: then he shears at the barn's tile, as before D1059. ⛔ **Remembered per
  barn, never worked out per frame**: forgotten when the paint, the buildings, the walls or the ground move (`Zones.Edits`,
  `StandingGeneration`, `Zones.WallGeneration`, the terrain counter) — derived, never hashed, never saved. The view may ask it every frame.
- **`WhereToShear` is deleted**, not kept as a wrapper: every head's spot is the fold, and a caller still keyed per head (A409's
  re-key on `art`) fails to compile at the merge rather than drawing the wrong place.
- ⭐ **The order is kept, not retired — a reading of "the shearing's order by the frontier as now"**: `ShearKey`'s strips and
  `ShearFrontier` are unchanged; what is retired is the strips' *walk* (the middle row). At the fold the order saves no step; it is
  which sheep leaves the fold next, and the shorn go back to the grass strip by strip. Kept because the frontier is saved in those
  keys: a save made mid-summer goes on shearing the same sheep, and `IsShorn` means what it meant. Renumbering by head would be one
  function and a save note, if Joe or the art lane wants it.
- **The herdsman** walks to the fold once; after each head he re-decides, and the fold being where he stands, arrives the same tick.
- **Tests** (`ShearingTests`, each red-checked, D326 — 6 mutants, **7 reds**): `TheHerdsmanShearsTheFlockAtTheFold` (every hand
  bound for the fold, every tick of shearing at it — 1 red: shearing at each sheep's own tile); `TheFoldIsThePastureTileNearestTheBarn`
  (the hay's tile, and the next nearest once that tile leaves the pasture — 1 red: the paint dropped from the cache's keys);
  `TheFoldIsWorkedOutOncePerChangeNotPerAsk` (100 asks, one working-out; then one more each for a building, the paint, the ground
  and a wall — 5 reds: each of the four keys dropped, and no cache). Replaced: D1059's `TheHerdsmanShearsEachSheepWhereItGrazes`
  and `TheShearingGoesAcrossThePastureInStrips`.
- **📏 Measured on copies of his saves** (`tools/harness/ZzShearField.cs`; the day the flock was last owed, fleeces that summer):

  | Save | Strips (D1059/D1060) | Fold (D1064) |
  |---|---|---|
  | Ashbourne (`ashbourne-larch-heath-28`, 29 head, two hands) | 32 by day 20–21 | **30 by day 10** |
  | `w10-sheep-ashbourne` (23 head) | 26 by day 22 | 26 by day 16 |
  | `w10-art-shearing` (14 head) | 17 by day 13 | 17 by day 10 |
  | `w10-art-shearing-a404` (14 head) | 15 by day 18 | 15 by day 15 |
  | Hollowmere (3 head, one hand) | 3 by day 12 | 3 by day 8 |

  The hay left at spring, strips → fold: Ashbourne 760 → 744, `w10-sheep-ashbourne` 774 → 790, `w10-art-shearing` 997 → 940,
  the A404 copy 1011 → 849, Hollowmere 538 → 592 — no herd went short (the same head at spring on every save), nobody died or left. ⚠️ **Ashbourne's 30 against 32 is lambs, not
  lost fleeces:** a lamb born behind the frontier is drawn shorn and never sheared that year (§12.5), and shearing done ten days
  sooner leaves fewer lambs born while it lasts — two that summer. The herdsman's summer at the fold: shearing 57 hand-ticks of 240
  on Ashbourne (109 in strips, its walks included), and with the shearing over sooner, tending shows (47 hand-ticks).
- **Goldens: none moved** (466 before and after, `git diff`). No posed golden holds a flock being sheared — the Phase 5 village's
  herd is cattle — so the expected move does not happen and there is nothing to ablate.
- **What Joe sees on this slice alone:** the herdsman walks to the pasture's edge by the barn and stands there through the shearing,
  while the sheep, grazing where they always did, turn shorn one at a time across the field. The hurdles, the gathered flock and the
  walk in and out are §13.4 — this slice is the place they will be drawn at.

### 13.4 The art lane (A-numbers, after the slice is in `main`)
- The hurdles (a small wattle pen, its gate toward the barn), drawn while `ShearIsOwed`.
- The gathered flock's places in and round the fold; the walk in and out with the sheep's own walk and facing — ⛔ never a
  slide (A410's magnet).
- Kept from A409: `Tool.Shears`, the beats, the stoop, the slimming, the fleeces. Dropped: A410's steering and pull
  (`ShepherdOn`'s stride pace stays only if he still walks in to the fold).

**✅ As built (A413, on `art`, after `main` was merged in — `VillageMap.Fold.cs`):**
- **The hurdles** stand while the flock is owed its shearing **and has a hand** (`FoldIsUp`; with nobody at the barn it grazes on,
  ungathered) — a wattle pen on the fold tile's far side from the barn, sized for the pasture's room (D1066) so it keeps one size all
  summer, its gate at the corner by the herdsman's hand and one hurdle swung open toward him. They come down when the last sheep let go
  is back at its grazing. ⚠️ **Placed from his drawn feet, not the fold tile's middle**: a person stands up from below their map point
  (`PersonPointUp`), and the first render had him and the sheep at his hand inside the pen's first row.
- **The flock** walks in from its grazing when the hurdles go up (1.5 tiles a tick); a save loaded mid-shearing finds it gathered.
  Inside, the unshorn wait **in the shearing's order** (`ShearKey`): the next at the gate, the queue a snake through the pen, so each
  sheep shorn moves the rest up **one cell**, the step running back through the queue as in a crowd. Only drawn heads
  (`HeadOnThePasture`) are queued.
- **Each sheep** walks out of the gate to his hand on the curve he slows to a stop by (A410's `ShepherdComes`), is shorn there (A404's
  slimming, `SnipsFrom` once it stands), faces him, and when the sim counts it shorn walks back to its grazing at a tile a tick, legs
  going. Its fleece is laid past it, away from the pen; the last three shorn lie there.
- **The pen on his left:** when the barn is to the fold's right the pen is on his left, and the sheep comes to his **left** hand —
  the probe found it walking round him otherwise (0.71 tiles from the gate).
- **Tending (H1):** A410's pull to his hand is gone (Joe's *"magnet"*); the beast he tends stays where it grazes and turns to him.
- **Kept:** A409's poses, the beats, the slimming, the fleeces; A410's `ShepherdOn` (he walks in to the fold once and stands).
  **Gone:** A410's `CalledToTheHerdsman`, `SheepComes`, and the fleeces on the open grass (`WhereTheFleeceLies`).
- **Checked:** the probe's `shearing:` line — the pen for a barn on each side and pastures of 1 to 32 head, and one sheep's summer
  sampled 200 times a tick (in, up the queue, out to him, back) with no jump, nothing over 2 tiles a tick and never a slide;
  red-checked (A413's §7 entry). Rendered on his `w10-shear-in-the-field`, and every fold sheep's drawn point logged per frame.

### 13.5 ✅ Joe's calls — in plain words — BOTH A (A412, 2026-12-05, *"Yes, both A"*, typed in the art session)
- **F1 — the fold.** **A (recommended):** the herdsman puts hurdles up by the barn each shearing summer and takes them down
  after — nothing for you to build. **B:** a sheepfold you place on the pasture, like a building.
- **F2 — the flock.** **A (recommended):** all the unshorn sheep wait in the fold, crowded, and go back out shorn one at a time
  — the field empties into the fold and fills again. **B:** a few at a time are driven in, the rest graze until called.

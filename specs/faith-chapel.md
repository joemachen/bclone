# Spec: 7B — Faith: the chapel, the priest and the church

> Status: **✅ BUILT (on `slice/faith-chapel`, cut from `main` at `7a3c5d1a`; D1231), REVISED AT JOE'S WORD (§0, D1232),
> MERGED INTO `main` (`04df4886`, D1233) AND PUSHED (D1234).** *(Read "🔨 BUILT ON … UNMERGED" until D1233; "NOT PUSHED" until D1234.)* Suite 3,037 / 0 / 5 (20m9s) at D1232. Both parts: the chapel, the priest, the service and the comfort; the church, placed or rebuilt
> over a chapel; since D1232 two cemetery sizes, the chapel and the large learned when a small's worth are buried, the service
> easing any one worry, the church at 40 burials — **30 since D1298** (Joe, F13: *"church only, at 30"*; §0 item 4). *(Read "the service easing grief only, learned at the fifth burial, the church
> at 80 people" until D1232; the numbers below are D1231's run.)* `ChapelTests` (20)
> red-checked; the suite 3,033 / 0 / 5; no golden moved. *(Read "🔨 BEING BUILT … Part 1 … first; part 2 … after it.
> Nothing is merged." until D1231.)* Started at Joe's *"Start 7B, the chapel"* (typed in the coordinator's session, 2026-12-15), the shape his call 1 as
> recommended (D1033). **No call of his is open:** the shape is his, the numbers (§6) are measured and his to overrule.
>
> Neighbours: `phase7-content.md` §4 (7B) and §5 (call 1, the whole proposal), `morale.md` (contentment, the causes and the
> two-cause line), `tavern.md` §5.4 and §6 (the keeper, the evening, the comfort — the shape this copies), `cemetery.md`
> (the burials this is learned from), `house-tiers.md` §4.5 and `bridges.md` §5.3 (a rebuild over a standing building),
> `rows-into-data.md` §4.3 (a pack adds its rows in the file and in C#, and `ShippedRowsTests` says so the day it forgets).

---

## 0. ⭐ Revised at Joe's word (D1232, 2026-12-15) — read this first

To `fd20f568`'s report, typed in the coordinator's session: *"chapel should unlock once the small cemetery is full. speaking of
which, we have 3 cemetery sizes. lets just do small and large. the small cemetery becoming full should unlock the large cemetery
and the chapel. and the chapel should do more than ease grief. it should also ease being unsettled. based on that trigger, when
should the church unlock?"* The coordinator read it back (*"Yes, as you read it"*); this session said it back here with the
years measured from his saves and three points of its own, and he answered *"Yes, build it"*. **What changed:**

1. **Two cemetery sizes** (`cemetery.md §5.2`, annotated): the medium is **retired** — a row still, so one standing in a save
   keeps working, but never on the bar and never placed (`retired`, a new building column). The small stays the first and the
   gift; the large is learned with the chapel.
2. **The chapel and the large cemetery are learned together when the village has buried as many as a small cemetery holds** —
   the small's own `graves` (20), read off its row, so a modder's small moves it too. In a village with one small cemetery that is
   the burial that fills it; in one with a second cemetery already (Willowdale: a small and a large, 19 buried between them) it is
   never later. This replaces `chapel_unlock_burials` 5. *(Joe's pick of the count over "a small actually full", said back to
   him: "Yes, build it".)*
3. **The service eases any one worry, the tavern's shape** — `only` is gone, the comfort a row like the tavern's: at the season's
   read a service takes one held cause off, whichever it is; the tavern and a service together, two. ⛔ D1033's *"eases only a
   death in the family"* is overturned, his — recorded in D1232, since an archived entry is never edited (`prove_archive.py`).
4. **The church is learned at 40 burials** (`church_unlock_burials`) — the large cemetery's twentieth grave, *the village has
   buried as many again*. This replaces `church_unlock_population` 80, which would have come before the chapel now.
   ⭐ **30 since D1298** — Joe, to the economy review's F13: *"church only, at 30"*. The chapel's twenty is unchanged; the church is
   the large's tenth grave, and Lore's line and the bar's wait line say *"half as many again"*. Measured on copies of his saves (the 30th and 40th
   death, run on unattended; a village that keeps burying buries each one within a season or so):

   | Village | Now | The 30th — the church | The 40th — as it was |
   |---|---|---|---|
   | Elderwood (wold-brook-99) | y51, 9 buried | **y77** | y84 |
   | Ashbourne (larch-heath-28) | y73, 20 buried (26 dead) | **y80** | y86 |
   | Ravenscar (pine-timber-15) | y70, 20 buried, a chapel standing | **y87** | y97 |

   No save of his is past 30 burials. One that is would be told nothing (the moment is said at the burial that reaches the number,
   §5.5) and would find the church on the bar — marked new in red until picked, as any building learned since it was saved.
5. **A rebuilt church keeps the chapel's name** (call 2 of this spec, his: *"Yes, build it"* to it as recommended).

**Measured** (his saves, latest of each; `chapel` = the twentieth burial, `church` = the fortieth):

| Village | Buried now | The chapel | The church |
|---|---|---|---|
| Ashbourne (larch-heath-28) | 20 by y66 — one small, full at the 20th; seven dead unburied after it | **y66** (79 alive) | about y88, at its 0.9 deaths a year |
| Willowdale (sorrel-marsh-52) | 19 by y65, in a small and a large (y59) | **its next burial**, about y65–66 | about y85, at its ~1 a year |
| Elderwood (wold-brook-99) | 9 by y51 | about y70 | — |
| Ravenscar (sloe-vale-56) | 5 by y46 | about y80 or later | — |

So the chapel moves from years 34–43 to about 66 at the soonest, and the church is past every village he has played (y65–78).
§4, §5.1, §5.5, §6 and §10 below say what is built now; each old line is kept as it was, marked *(until D1232)*.

---

## 1. Goal

A death in the family is the commonest thing that unsettles a household (D797's causes), and today only the tavern and
midsummer ease anything — and they ease *any* cause. **A chapel gives grief its own answer, and only grief.** *(⛔ until D1232:
the chapel now eases any one worry, the tavern's shape — §0.)* Joe's words
(D1031): *"faith in (it should be a 'content' factor, not a separate thing/pill for each villager."*

⛔ **What it never is** (`phase7-content.md §5`): a faith meter, a pill, a piety number or a religion on the villager; a buff to
work, health or births (D207); a sect, a conversion or a choice between faiths; a named real-world church. The words stay
*chapel*, *church*, *priest*, *service*.

## 2. Pillars and non-negotiables

- **§2.8 contentment** — a comfort, the tavern's shape: a second list beside the causes, never a negative weight.
- **§1.1 legible** — a named comfort for a named cause; the card says which: *"Mara is content — they are grieving Tobias,
  but the services at the chapel make up for it."*
- **§1.4 people** — the commonest story (a death) gets a place in the village, and a person who leads it.
- **§0.1 not a slot machine** — it eases grief only, so it cannot stack with the tavern into *"a bar the player maxes by building
  one of everything"*. A villager with no grief gets nothing from it. *(⛔ until D1232. Now it eases any one worry: with a tavern
  and a chapel in reach, a villager with two worries can read content. Said to Joe before he chose it; his. Each comfort still
  takes off at most one cause, never below nought, and only for a villager who went.)*
- **A village with no chapel reads exactly as today** — every new state is sparse in the hash; no golden can move unless a
  golden village raises a chapel, and none does.

## 3. What exists today, read off the code (`7a3c5d1a`)

| Thing | Today | 7B needs |
|---|---|---|
| **The comfort list** | `contentment_comforts`: `TavernEvening`, `MidsummerAtTheFountain`; each eases *any* held cause (`ContentmentSystem.ReadTheSeason`) | `ChapelService` (2), and a column `only` that names the one cause a comfort may ease |
| **Grief** | `ContentmentCause.DeathInTheFamily`, held 4 seasons after a death of the household or the partner; said *"they are grieving Tobias"* | read as it is |
| **A keeper who opens a building** | the tavern keeper (`JobKind.TavernKeeper` 19): open only while seated; one a tavern; asked for after the merchant; stands down in famine | the priest (`JobKind.Priest` 22): the same, with nothing to carry |
| **An errand from home** | the tavern evening (`TryGoToTheTavern`): offered where a rest at home begins, every `tavern_every_days`, to an adult within `tavern_reach_tiles` of an open tavern | the service (`TryGoToTheService`), the same shape, before the tavern |
| **Burials** | `Villager.BuriedAtTick`, saved and hashed; `SimWorld.GraveGeneration` the count, derived, bumped at each burial | `BurialsEver`, the same count by its own name; the chapel learned at `chapel_unlock_burials` |
| **The most ever alive** | `SimWorld.MostEverAlive` (the wooden bridge's gate) | the church learned at `church_unlock_population` |
| **A rebuild over a standing building** | a house's (`RebuildsHome`, the family lives in the old until the new is done) and a bridge's (`RebuildsBridge`) | a chapel's: `ConstructionSite.RebuildsChapel`, the chapel in use until the church is done (part 2) |
| **The rows** | jobs, skills, buildings, tech nodes and comforts in `data/sim.config.json` and equal built-ins in C# (7A) | each new row in both |

## 4. What the player sees — in order

1. **The moment** the chapel is learned — *(since D1232)* the burial that brings the village's dead to a small cemetery's 20:
   *"Small cemetery 1 is full — twenty of the village's own lie there. The village needs more ground for its dead, and somewhere
   to mourn them: a large cemetery and a chapel can be built, and a priest will lead its services."* — or, when that burial was not
   into a small it filled, *"The village has buried twenty of its own — as many as a small cemetery holds. …"* the same after it.
   Lore's *The chapel* counts *"n of 20"* and names the large cemetery too (a node of the large's own beside it took Lore past
   the smallest screen at the dial's 150 %, the probe's `tech tree:` line); the large's refusal on the bar counts the burials. *(Until D1232:)* the fifth burial: *"The village has buried five of its own. It wants somewhere to
   mourn them — a chapel can be built, and a priest will lead its services."* The chapel joins the build bar; Lore shows the
   node (*"5 of 5 buried"*).
2. **The chapel** — placed among the homes. Its card: its priest (*"Edith leads the services"*), and one sentence — open, and
   how many homes are within its reach; or shut, and why: *"No priest — the chapel holds no services until somebody leads
   them"*, *"No services while the village is short of food — its priest is needed for the food first"*.
3. **The priest** — *"leading the services"* on their card; at the chapel a day at a time, the teacher's day.
4. **Every tenth day**, adults whose homes are within reach walk to the chapel as their evening begins, sit through the
   service, and walk home: *"at the service"* on their card.
5. **On a person's card** (the contentment tooltip): *"Mara is content — they are grieving Tobias, but the services at the
   chapel make up for it."* Someone with no grief reads exactly as today, whether or not they went. *(Since D1232, any worry:
   "…they have no roof of their own, but the services at the chapel make up for it.")*
6. **The church** (part 2) — *(since D1298)* learned at the thirtieth burial, *"The village has buried thirty of its own. …"*;
   *(D1232 to D1298)* learned at the fortieth burial: *"The village has buried forty of its own. A
   church can be built, or a chapel rebuilt as one where it stands …"*; *(until D1232)* learned when the village has once held 80 people: *"…a church can be built, or a chapel rebuilt as
   one where it stands."* A chapel's card offers *Rebuild as a church*; the chapel holds its services until the church is
   done, then the church reaches 20 tiles where the chapel reached 12.
7. ⛔ **Never:** a number, a bar, a faith or piety on anybody, a chapel that changes anybody's work, health or children.

## 5. The shape

### 5.1 The comfort — `ChapelService` (2), eases any one worry *(since D1232)*

```
{ "comfort": "ChapelService", "at": 1, "eases": 1 }
```

⭐ **As built since D1232:** the tavern's row exactly — held when the villager went to `at` services this season, it takes `eases`
(1) off the held causes' sum, never below nought, banking nothing. No `only` column: it was built and taken out the same day. The
rest of this section is D1231's, kept as it was *(until D1232)*:

```
{ "comfort": "ChapelService", "at": 1, "eases": 1, "only": "DeathInTheFamily" }
```

- **Held** at the season's read when the villager went to at least `at` services this season (`Villager.ServicesThisSeason`).
- **`only`** (new column, default none = any cause, so the two shipped rows are unchanged): the comfort takes off **at most the
  named cause's own weight, and only while that cause is held.** Grief not held — the comfort is not held either: nothing
  eased, nothing said. A modder may write `only` on any comfort.
- **Never below nought, banks nothing** — the tavern's rule. All eases are subtractions from one sum clamped at nought, so the
  order the rows are read in changes nothing.
- ⭐ **The two-cause line stays**: grief and a far walk, with a service, is one cause; with the tavern too, none. Grief alone,
  with a service, is none.
- Validated at load: `only`, when given, names a cause in `contentment_causes`.

### 5.2 The chapel — `BuildingKind.Chapel` (44)

A workplace for one priest, 3×2 (a nave), logs and some stone, `burns` (timber roof), no fire kept, a roof to stand under (the
service is not spent in the weather — `ShelterAt`, the school's line, as a roof). **Open while a priest is seated** — the
tavern's rule without the ale. Within reach is the home's walk in the one cost field (§2.6), `chapel_reach_tiles`.

### 5.3 The priest — `JobKind.Priest` (22)

- **Their day:** at the chapel a day at a time (`LeadingTheServices`), the teacher's and the keeper's shape; nothing carried,
  no tool. *(As built:)* the walk there is the congregation's own state, `WalkingToTheService`, the chapel fixed at
  departure — a priest's walk goes on where a shut chapel turns a churchgoer home — and the day ends home (`TravelingHome`),
  as the keeper's and the teacher's do.
- **Who asks for them:** one a standing chapel or church (`PriestsWanted`), after the groundskeeper in the quota and in
  `KindsInOrder` — a comfort, out of what is left; **stands down in famine** (*a need before a comfort*). The player's number
  overrides, as every trade's (D109).
- **Never at their own service** — their chapel is their work, not their evening (the keeper's rule).
- **A skill, the tavern keeper's kind** (W5): *ministry* (skill 22), years, tiers and a mastery line, nothing faster —
  *"{0} has led the services for {1} years. Nobody here grieves alone."*

### 5.4 The service — an errand from home

Offered **where a rest at home would begin**, after the grave and **before the tavern** (a family's own before an evening
out), to a working-age adult at their door, empty-handed, whose home is within `chapel_reach_tiles` of an **open** chapel or
church (`church_reach_tiles` for a church), not its own priest, and who has not been for `chapel_every_days`.
`WalkingToTheService` → `AtTheService` for `chapel_sit_ticks`, the day counted (`LastServiceDay`, `ServicesThisSeason`,
cleared at the season's read; the chapel's own `EveningsThisSeason` for its card), then home the ordinary way.
⚠️ An errand, never a rest (the D513 trap): the walk home is `GoHome`. Shut on the walk there (the priest stood down) — they
turn for home. Children do not go; contentment is an adult's (D802).

### 5.5 Learning it

⭐ **Since D1232:** the chapel — and with it the large cemetery, named on the chapel's Lore node (a node of its own did not fit
Lore at the dial's 150 %) —
is learned when `BurialsEver` reaches the small cemetery's `graves` (condition `TechCondition.SmallCemeteryFull`); the church
when it reaches `church_unlock_burials` (30 since D1298, 40 until then; condition `TechCondition.Burials`). Both read the count, no latch, nothing hashed.
Each moment is raised by the burial that crosses the number (`Bury` → `NoticeTheBurials`), once in a village's life; a save
already past a number is told nothing and finds the buildings on the bar. The church's population moment and its two hooks (a
birth, a band settling) are gone with the population. The lines below are D1231's *(until D1232)*:

- **The chapel** — a Lore node, `chapel`, on the *gathering* trunk beside the cemetery, **requiring `cemetery`**; condition
  `TechCondition.Burials` (new), `BurialsEver` against `chapel_unlock_burials`. The gate (`WhyNotYet`) reads the count: no latch,
  so nothing new is hashed (D313's shape, the cemetery's first death) — the count goes N−1 → N once in a village's life, and an
  older save already past it never says the moment.
- **The church** — a node `church`, requiring `chapel`; condition `TechCondition.ChurchVillageSize` (new), `MostEverAlive`
  against `church_unlock_population`. Its moment is said once, at the birth or the band settling that makes it true — asked
  before and after, the bridge's shape (`NoticeTheChurch(knewTheChurch)`) — or, the village already that big when the chapel
  is learned, in the chapel's own moment. *(As built: no flag. The spec's first draft had a saved `SaidTheChurch`; the
  before-and-after test needs none, and an older save already past both is simply not told.)*

### 5.6 The church — `BuildingKind.Church` (45) (part 2)

The chapel grown — **the same 3×2 ground in stone**, so it can be raised where the chapel stands (the house ladder's *same
ground, drawn bigger*). It does nothing a chapel does not do, only for more homes: `church_reach_tiles` (20, midsummer's
reach). The same priest (`AlsoWorksAt`).

- **Placed fresh** like any building, once learned.
- **Or rebuilt over a chapel** — the chapel's card offers *Rebuild as a church* (the card's one button, the bridge's *Rebuild in
  stone*, its cost and what it does in the tooltip): a site carrying `RebuildsChapel` stands on the chapel's own ground
  (`StandsOnABuilding`, the repair's and the house rebuild's way — no clearing, no second shape on the ground). **The chapel
  holds its services until the church is finished**; then the workplace is the church — `RaisedAs` Church, its name and its
  priest kept, raised now, the church's reach. The chapel's materials are not refunded. Said in the log: *"Chapel 1 is rebuilt
  as a church — its services reach homes 20 tiles off, where the chapel's reached 12."*
- *(As built:)* the button **marks at the click** — the house rebuild's way, not the bridge's question (D1197 asks first because a
  bridge's stone site stands at a bank the player cannot see from the card; a chapel's stands on the chapel); a mistaken click
  is called off from the site's card, what was delivered going back. Refused, and not offered, before the church is known, on a
  church, while one is going up there, or while the chapel is being pulled down (`WhyNoChurchRebuild`, the sim's sentence).
  An untouched repair on the chapel is called off (the rebuild mends it), and no repair is raised while it stands. Pulling the
  chapel down or moving it calls the rebuild off.
- ⚠️ **The name is kept, word for word** — a chapel the village calls *"chapel 1"* is still *"chapel 1"* as a church, until the
  player renames it from its card. Kept because the name is the building's history (D1172); his to overrule.

## 6. The numbers — measured, his to overrule

Read off Joe's played saves (`%APPDATA%/Godot/app_userdata/bclone/saves`, read only), every save folder past year 3, its
latest save; the population counted from births, arrivals, deaths and departures:

| Village | 1st burial | 3rd | 5th | 10th | first 60 alive | first 80 alive |
|---|---|---|---|---|---|---|
| Ashbourne (larch-heath-28) | y26 (31 alive) | y38 (45) | **y42 (61)** | y53 (76) | y41 | y55 |
| Elderwood (wold-brook-99, his Run A) | y33 (37) | y35 (50) | **y39 (54)** | — | y42 | y49 |
| Willowdale (sorrel-marsh-52) | y26 (21) | y32 (39) | **y34 (39)** | y53 (90) | y43 | y49 |
| Ravenscar (sloe-vale-56) | y31 (30) | y33 (43) | **y43 (70)** | — | y39 | — |

- ⭐ **Since D1298: `church_unlock_burials` 30** (Joe, F13: *"church only, at 30"*; §0 item 4's table). The line below is D1232's.
- ⭐ **Since D1232: no `chapel_unlock_burials` — the small cemetery's `graves` (20); `church_unlock_burials` 40** (§0's table).
  The two lines below are D1231's *(until D1232)*.
- **`chapel_unlock_burials` 5** (the content spec's own recommendation): the fifth burial lands years 34–43, four to ten years
  after the first — the cemetery is the first death's answer, the chapel the village's answer once it has a habit of loss.
- **`church_unlock_population` 80**: first reached years 49–55 — a decade or more after the chapel.
- **`chapel_reach_tiles` 12** (the tavern's, D847), **`church_reach_tiles` 20** (midsummer's).
- **`chapel_every_days` 10** — three services a season, one enough to ease grief; half the tavern's walking.
- **`chapel_sit_ticks` 2** (the tavern's).
- **The chapel:** 3×2, 30 logs and 10 stone, 40 work ticks, one seat, wears 8 / 12 / 20 years (the tavern's order). **The
  church:** 3×2, 20 logs and 60 stone, 80 work ticks, one seat, wears 16 / 24 / 40 years (stone, twice the chapel's).

## 7. Determinism, the hash, saves, goldens

- **Hashed, sparse and tagged:** `Villager.LastServiceDay` (45), `ServicesThisSeason` (46); the comfort bit rides in
  `ContentmentComforts` (already hashed). `ConstructionSite.RebuildsChapel` mixed as a byte (`0xC9`) for a rebuilding site
  only; a church's `RaisedAs` already is (W6's infirmary). A village with no chapel hashes as it did.
- **Not hashed:** `BurialsEver` (derived, rebuilt on load — the count of `BuriedAtTick`, which is hashed). Nothing else new.
- **Saved:** the villager's two counts and the site's flag, each only when set; an older save reads nought. No format bump.
- **Goldens:** none should move — no golden village raises a chapel, and learning the node hashes nothing. A new job id and two
  building ids are appended; anything that mixes a per-job or per-building array densely would move a golden, and the goldens
  grep is the proof. **The modded test trade `Boatman` moves 22 → 23** (`ModdedJobTests`, `ModdedBuildingTests`,
  `FifthBatchTradeTests`), as it moved for the herbalist.

## 8. For the art lane (D774) — a request, not drawn here

**Stand-ins in the view until then (as built):** the chapel a plain thatched roof (`RoofOf(JobKind.Priest)`), the church the
same in slate (`ChurchLook`, by `SimWorld.IsAChurch`, the infirmary's way); the priest's trade colour `#3b3548`, a stand-in
aubergine-black (`TradeGlyph`, `BuildingGlyph`, the map's workplace colour); the priest a figure in that colour to the ankle,
bare-headed, no tool (`PersonPainter`); at the service and at work, indoors (`VillageMap.Indoors`). On the build bar under
*Civic*. The build-bar and Professions icons are on the probe's `ArtAwaited` (`buildings/chapel`, `buildings/church`,
`trades/priest`) — their rows keep a glyph, and the probe asks for them to come off the list when painted.

| Piece | What it needs |
|---|---|
| The chapel | a 3×2 timber nave with a small bell-cote, its door on the long side; worn and ruined stages as every building |
| The church | the same 3×2 ground in stone, a tower at one end; the same stages |
| The priest | a figure: a long dark robe, bare head; *leading the services* at the chapel's door |
| At the service | villagers indoors (the tavern's *Indoors* rule), or a few at the door as they arrive |
| A face for the build card and Lore | the chapel and the church |

## 9. Edge cases

- **Grief and no chapel in reach** — the comfort is never held; the cause stands, as today.
- **A service and no grief** — they go (the households in reach go), it eases nothing, the card says nothing of it. *(⛔ until
  D1232: now it eases whatever they hold; with nothing held it eases nothing and says nothing.)*
- **A village whose second cemetery came first** (since D1232) — the count is the village's, so a small and a large sharing its
  dead teach the chapel at the twentieth burial all the same, the moment's second wording.
- **A medium cemetery in an older save** (since D1232) — it stands, takes its dead and wears as before; only no new one is placed.
- **The priest dies or leaves** — the chapel is shut until another is asked for; a service on its way turns for home.
- **A chapel pulled down or fallen in** (`Closed`) — not open; its rebuild into a church, if one is under way, is called off by
  the pull-down as any site on it is.
- **A rebuild finished with no chapel left** (pulled down meanwhile) — said in the log as a warning, nothing raised (the house
  rebuild's line).
- **The tavern and the chapel the same evening** — the service first, home, then the tavern offered as the next rest begins:
  both on one evening is allowed, and each eases what it eases.
- **An older save** — no chapel, no counts; past five burials already, the moment is not said (no latch), the chapel simply on
  the bar.

## 10. Testing (TDD; every guard red-checked, its reds counted — D326)

`ChapelTests` (new), the fixture village posed:

1. A chapel with a priest: an adult within reach goes to a service every `chapel_every_days`, sits `chapel_sit_ticks`, goes home;
   one beyond reach does not; the priest does not go to their own.
2. No priest — no service; the card's sentence says why; in famine the priest stands down and the card says so.
3. The comfort: grieving and at a service → grief eased, unsettled → content, the bit set; grieving with a second cause and a
   service → one cause; not grieving and at a service → no bit, nothing eased; grief and the tavern and a service → never below
   nought. The card's sentence names the services.
4. `only` validated: naming a cause not in the list is refused at load; a row without it eases any cause (the tavern's unchanged).
5. Learned: the chapel refused before the fifth burial with its sentence, allowed at it; the moment said once; Lore's node
   progress *n of 5*.
6. Hiring: one priest a standing chapel, none for a site; after the groundskeeper.
7. Saves: the counts round-trip; a save without them reads nought. Hash: a village with no chapel hashes as before.
8. Part 2: the church refused before 80 ever alive; placed fresh it serves to 20 tiles; a rebuild over a chapel keeps the chapel
   open until finished, then the workplace is a church with its priest and name kept, reach 20; the rebuild survives a save.

Plus `ShippedRowsTests` (the rows in both places) and the four checks.

⭐ **Since D1232:** 3 becomes *any one worry eased* (a roofless adult at a service reads content; grief and a roofless home with a
service is one cause; with the tavern too, none) and 4 goes with `only`; 5 reads *the twentieth burial* (the small's graves),
with both wordings of the moment and the large cemetery learned with it; 8's church at *the fortieth burial*. New: the medium
refused (`WhyNotYet`, `Mark`) and off the shipped bar while one standing in a save takes its dead.

**As built — `ChapelTests`, 20 tests, and the red-check (D326).** The tests pose a village's dead by `SimWorld.GraveGeneration`
(its setter `internal` for that, the one pose the count needs); the moment's own test buries one by the real path, with
`chapel_unlock_burials` 1. Fourteen guards broken one at a time and the suite's `ChapelTests` run against each:

| Broken | Reds |
|---|---|
| the service out of both rest chains | 1 |
| the comfort never held | 3 |
| `only` ignored | 1 |
| the priest out of `KindsInOrder` | 1 |
| `only`'s validation gone | 1 |
| the fifth burial's moment not said | 1 |
| the two villager fields out of the hash | 2 |
| the reach not asked | 1 |
| ⚠️ the priest allowed at their own service | **0** |
| the rebuild's finish raising nothing | 2 |
| ⚠️ the rebuild's hash byte gone | **0** |
| the rebuild's flag not loaded | 1 |
| the pull-down not calling the rebuild off | 1 |
| *"being rebuilt already"* not asked | 1 |

**D1232's nine guards**, `ChapelTests` and `CemeteryTests` against each — none scores zero:

| Broken | Reds |
|---|---|
| a retired row let through the gate | 2 |
| the large cemetery's own gate gone (the first death teaches it) | 3 |
| the chapel back at the fifth burial | 3 |
| the small's graves not read off its row (20 always) | 3 |
| the moment's *"… is full"* wording never chosen | 1 |
| the church learned with the chapel | 2 |
| the church's moment never said | 1 |
| the service's comfort never held | 4 |
| Lore's progress for a small's worth stuck at nought | 1 |

**Two of D1231's guards score zero, and are kept** (CLAUDE.md): the priest's own-service test cannot be reached in play — the priest's day
sends them to the chapel from `Decide` before the rest chain is asked, as the tavern keeper's does — so it is a belt for a path
nobody walks today; and the rebuild's byte is seen by no test because the site's arrival moves the hash anyway. It keeps two
villages that differ only in that flag from hashing alike.

## 11. Build order — a step a commit

1. This spec; the claim (done, `961548c9`).
2. Part 1: the rows (job, skill, building, node, comfort, keys) in C# and the file; `only`; the priest's day; the service; the
   comfort; learning; the card sentences; the view's stand-ins and bar; tests red-checked. **Done.** No probe line of its own:
   the probe's `spoilers:` line holds the priest unoffered at the founding and offered once learned, and `ui icons:` holds the
   three pictures as awaited.
3. Part 2: the church — row, node, the rebuild over a chapel, the card's *Rebuild as a church*; tests red-checked. **Done.**
4. The four checks; docs. *(Built as one commit, not a step a commit: the two parts share every file but the rebuild's.)*

## 12. Definition of Done

1. This spec current; its status true.
2. Both parts built; `ChapelTests` and `ShippedRowsTests` red-checked and green.
3. No golden moved (the grep identical), or each move explained and proven by ablation.
4. The four checks green; `check_habits.py` green.
5. DESIGN §4, §6 and §7, HANDOFF, `phase7-content.md` and `morale.md` say what 7B is and where it is.

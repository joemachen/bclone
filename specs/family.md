# Spec: Family — widows and orphans, courtship and weddings, childhood

**Decisions:** D1370 (this document), D1372 (§3 built, Joe's picks), D1373 (§5.1–§5.2 built). Joe's three ideas of 2026-12-21, DESIGN §4's list items 14–16, his words as relayed by the
coordinator; his *"proceed with both systems and art as planned"* (2026-12-22), the plan being this proposal for systems.
Neighbours: `chronicle.md` (parents kept, the kin bar, the person's page, the village tree), `family-sigils.md` (a line is a
surname), `cemetery.md` (a grave beside a partner), `morale.md` (grief, leaving), `gifts.md` and `minstrels-and-bonfire.md` (the
gatherings), `school-and-education.md`, `names-and-birthdays.md` (the older partner's name, D467).
**Status:** 🔨 **§3 BUILT — WIDOWS AND ORPHANS (D1372); §5.1–§5.2 BUILT — CHILDHOOD (D1373); BOTH PLAYED BY JOE AND MERGED INTO
`main` (`894da3df`, D1376) AND PUSHED (D1377); §4 (COURTSHIP AND WEDDINGS) PLANNED FOR LATER — A PROPOSAL WITH OPTIONS FIRST, NOTHING BUILT
BEFORE HIS PICKS; §5.3 (CHORES) PICKED, NOT BUILT.** *(Until D1377: "… MERGED INTO `main` (`894da3df`, D1376), NOT PUSHED.")* *(Until D1376: "… BOTH ON `slice/family`, NOT MERGED; §4 (COURTSHIP AND
WEDDINGS) AND §5.3 (CHORES) PICKED, NOT BUILT.")* *(Until D1373: "§3 BUILT … §4 AND §5 PROPOSED, PICKED, NOT BUILT.")*
Joe's picks (§7), 2026-12-22: *"all as recommended"* — 1A to 9A, so widows and orphans first, then childhood, then courtship and
weddings, then chores. ⏸️ **Still open in §3:** the village tree's second knot (§3.1, *Built*). *(Until D1372 this read "📝 PROPOSED —
NOTHING BUILT … ⏸️ Joe's picks (§7) before anything is built.")* The proposal in plain words is `family-proposal.md` in the
coordinator's notes folder.
Joe + Claude Code.

---

## 0. Joe's words (as relayed, 2026-12-21)

> *"Widows and orphans. `PartnerId` is never cleared, so nobody remarries. I also found no code that moves a child to another
> household, so orphans seem to stay in their house alone. Remarriage and taking in children were central to medieval life, and
> they're the stories your pitch promises."*
>
> *"Courtship and weddings. Partners are matched by lowest eligible villager ID, then get a log line. Pair people who've actually
> crossed paths (tavern, chapel, work), then have neighbours turn up with ale."*
>
> *"Childhood. Under-12s get school and little else. They're excluded from the tavern, chapel, midsummer and midwinter fire.
> `gifts.md` planned for them to walk with a parent, but it was built without that. Add tagging along first, then small chores like
> minding hens or gleaning."*

## 1. Goal, and the pillars it answers to

The village's families are where §0's *people stories* live, and today a family's shape is fixed at the first pairing: one partner
for life, a child's household is wherever they were born, and a childhood is a house and a school. The goal is three slices that
let a family change over a lifetime the way the medieval families it is drawn from did — and say so in words.

- **§1.4 people, not spreadsheets** — the reason: who married whom and why, who took in whom.
- **§1.5 generational time** — a widow's second family, an orphan raised by an aunt, a farmer's child who learned at a parent's
  side: inheritance with a shape.
- **§1.1 / §1.6 legibility** — every rule one sentence the player can read off a card; nothing scored, nothing hidden.
- **§1.2 pace** — nothing here asks the player for anything. **There is no matchmaking screen and no adoption button.**

## 2. Measured — what exists (`main` at `41f0e503`)

### 2.1 In the code

- **Pairing** — `HouseholdSystem.FormNewHouseholds`, at the year's turn (the first day of spring): each seeker (alive, unpaired,
  not a child, `leave_home_age` 18 or over) takes the **first seeker in `world.Villagers` order** from another household who is not
  kin (`FindPartner`). No age rule. The couple moves into an empty house or one marked out for them; the older's surname (D467);
  one log line.
- **`PartnerId` is never cleared** (no assignment of 0 anywhere in `Kith.Sim`), and `IsSeekingAHome` asks `!IsPaired` — **a widow
  never seeks again**. `chronicle.md §2.1` records it as *"one partner for life … so there are no half-siblings"*; the page
  (`Paired`, `FamilyOf`), the village tree (a couple drawn once), the grave (`cemetery.md`: beside the partner), grief
  (`ContentmentSystem`: the household's dead and the partner) and the songs all read one partner.
- **The kin bar already refuses a shared parent** (`SimWorld.AreKin`: `Shares(parents, parents)`), so half-siblings from a second
  marriage would be kept apart with no new rule.
- **Nobody is ever moved to another household but by pairing** (`HouseholdSystem.MoveIn`). A house whose adults die keeps its
  children. **A child cannot keep a house:** water (`TryDrawWater`), firewood and the ordinary food fetch (`PlanFetch`) are
  `CanWork` errands; a child makes only the hungry restock (D1189, *"Children may fetch. It is carrying, not work"*). A house of
  small children lives on what the market brings.
- **Leaving never orphans anyone:** a couple leaves with its children; the last adult of a house takes the children
  (`ContentmentSystem`: `aCoupleGoes || !anAdultStays`).
- **A child is under `adult_age`, 12** (`LifeStage.Child`, `CanWork`). The tavern (`TryGoToTheTavern`), the chapel
  (`BehaviorSystem.Chapel`), midsummer and the midwinter fire (`BehaviorSystem.Civic`) all ask `CanWork` first: **no child goes to
  any of them.** A child's day is home, the hungry restock, and school (5–12, `GoToSchool`) where one stands. `gifts.md §5.3`'s
  *"children walk with a parent who goes"* was built as *"children stay home — no child errand exists to follow a parent with"*
  (D1115).

### 2.2 On Joe's saves (`tools/harness/ZzFamily.cs`, a copy of his saves read as they stand, nothing stepped)

The newest save of each of his villages: 187 read, 70 refused (older formats). **47 villages past Year 20 with 30 or more people
ever** (Years 27–93; **4,271 people ever, 3,404 alive**), every one with a market:

| | |
|---|---|
| **Widowed** (a partner died while they lived on) | **361**; alone a median **8 years** a village (0.7–14.3); **136 widowed and alive** in the saves now |
| **Age when widowed** | median **57** (quartiles 50 / 57 / 62). **18–40: 19** (alone a median 25 years, 17 alive) · **41–50: 95** (9 years) · **51–60: 133** (5.8) · **61+: 114** (5.8) |
| **Orphans** (both recorded parents gone before the child was 12) | **2 of 1,492** children with parents recorded (parents kept since D1138): siblings in one Willowdale, both parents of fever; the elder is past 12 and keeps the house |
| **Houses of children only, now** | **0** (four Year 0–2 test valleys hold one surviving infant alone; not a village) |
| **Children** (under 12) | **769** of 3,404 alive; **216** at school, **342** under five, **211** aged 5–11 not at school; 37 of the 47 have a school |

**What it says.** Widowhood is common and late: most widows are in their fifties and sixties, so remarriage is mostly an older
person's story and adds few children. **Orphans are rare** (the village is rarely so short of food that both parents of young
children die) — but when it happens the children are stranded, because a child cannot fetch water or firewood. And **two children
in five of school age, and every child under five, spend every day at home.**

⚠️ **The age rule is not optional.** Today's free seekers are nearly all 18–20-year-olds who pair at their first year's turn. A
widow of 57 put into today's rule would be paired with one of them.

## 3. Widows and orphans (§4's item 14)

### 3.1 A second marriage

- **Mourning.** A widowed villager may seek again a year after the death (the grief cause's own year, `contentment_causes`' held
  seasons) — said on the card: *"Widowed in Spring, Year 40 — may marry again from Spring, Year 41."*
- **Who.** Another free adult — widowed, or never paired — **within `remarry_age_gap_years` (10) of their age**, not kin, not their
  own household. Seeking again never makes anyone wait longer than today: a widow whom nobody suits stays widowed, as all do now.
- **Where they live.** The one with children at home keeps their house; the other moves in and takes its name (the household's
  surname, as a younger partner does today). Neither or both with children: the older's house (D467), the other's children coming
  with them, if the house has room for all (`max_household_size`, the tier's); otherwise they do not pair this year.
- **What is kept.** `PartnerId` is the living partner; **`FormerPartnerIds`** (in order, with the year each ended) is new, saved
  and hashed (pairing reads it). The chronicle reads both: *"Paired with Mira Cooper in Year 12, widowed in Year 40; paired with
  Edda Weaver in Year 44."* A grave goes beside the partner they died married to, else the first; the village tree draws a second
  marriage as a second knot beside the first, each child under the couple it was born to.
- **Children keep their birth surname** — a stepchild is not renamed, so their sigil stays their line's (`family-sigils.md §3`).

**✅ Built (D1372)** — `HouseholdSystem.Family.cs`, `SimWorld.Family.cs`; `remarry_mourning_seasons` 4, `remarry_age_gap_years` 10.
Where building it said more than the words above, it is said here:

- **A second pass at the year's turn, after the first pairings** (`PairTheWidowed`): the widowed, in id order, each take the first
  free adult who fits. So a first pairing is never taken from anybody: two young seekers still pair with each other, and a widow is
  matched only from who is left.
- **The date said is the first year's turn after the mourning**, since pairing is only ever at the turn: widowed in Summer, Year 10
  → *"Widowed in Summer, Year 10 — may pair again from Spring, Year 12."* Once past it: *"free to pair again at the year's turn"*.
  On the card (the family line, cached once a tick) and on the page after the pairing line.
- **Never their own child**, as well as never kin, never their household: the kin bar sees grandparents and cousins, not a parent.
- **A never-paired partner moves into the widowed's house** (theirs is their parents'), bringing the share of their family's larder
  a first pairing brings (`TakeDowry`). Of two widowed, the one with family at home keeps the house; else the elder's.
- **The widowed who move bring their whole household** — their children, and any step- or grandchildren living with them — every one
  keeping their own surname; the partner who moves takes the house's. A house left empty carries its larder across.
- **No bed for all of them: that match is passed over and the next tried** — never a wait for the whole year when another fits.
- **The page:** *"Paired with Mira Cooper, widowed in Year 40; paired with Edda Weaver in Year 44; three children, all living."* —
  the former partners' years when kept (a founder's is not), the children counted across both.
- **The grave:** beside the partner they died married to, else beside a former one, the first first (`PlaceFor`, `BesideWhom`).
- **⏸️ Not built: the village tree's second knot.** The tree places each person once: the first pairing stays a couple, the second
  partner is a person of their own, and a child hangs under the parent recorded first. Drawing a second knot is the tree's view,
  painted by the art lane — the next piece, not this one.
- **Measured, the cost of it:** in the shipped config's five unattended century valleys, seed 1's two second marriages moved its
  century, and a band refounding it 45 years later lost three to the cold. `ShippedConfigTests`' four-buildings guard is posed with
  second marriages off, as with fever (D993). Across the five valleys, built and unbuilt, the rest moved as a reshuffled century does: marked 185 starved, 64 aged before, 179 and 72 after; the peaks 97 and 95.

### 3.2 Orphans taken in

- **When.** The day a house has no one 12 or over alive in it (a child of 12 already keeps a house; that stays).
- **By whom, in order:** a grandparent's house; then an aunt's or uncle's (a parent's sibling, from the parents kept); then a grown
  sibling's; then **the nearest house with a couple and room** for all of them. **Siblings go together**; split only if no house can
  take them all, the youngest first to kin.
- **What happens.** They move household that day (`HouseholdId` changes; surname kept), carrying their house's larder with them;
  the old house stands empty for the next couple (`FindAnEmptyHome`). One log line and a line on each child's card and page:
  *"Tom and Rose Ashford went to live with their grandmother Mira Ashford, after the fever took both their parents."*
- **Nowhere to go** (a village of one): they stay, and the card says so.
- **Grief.** Contentment is an adult's (D802); a child has none to lose. The dead parents' grief reaches whoever it reaches today.

**✅ Built (D1372)** — `HouseholdSystem.TakeInTheOrphans`, asked every day with the roofless. Said more exactly:

- **The order is the houses, each once:** every grandparent's (the eldest child's parents' parents first), every aunt's or uncle's,
  every grown sibling's, then the couples — two grown partners under one roof — nearest by the tiles between the doors, the lower id
  on a tie. Each must be alive and grown, and the house must have a bed free for each child (`house_capacity` less who lives and
  lodges there).
- **Split only when no house takes them all:** the youngest first, each to the first house with a bed. A child no house can take
  stays; their card and page say *"No grown-up is left at home, and no house in the valley has room to take them in."*, and the log
  said it once, on the day.
- **The larder** goes to the first house that took them, once the house is left empty; a child left in it keeps it.
- **The page and card:** *"Went to live with Mira Ashford, their grandparent, in Spring, Year 40."* — *their grandparent*, *their
  parent's sibling*, *their sibling*, *a neighbour* (the elder of the couple), read from the parents kept, so no gender is said.

## 4. Courtship and weddings (§4's item 15)

> ⏸️ **Planned for later, and reopened (D1376).** Joe, after playing §3 and §5: *"family work merge first, with weddings planned for later. i dont have a strong vision for how it should play out"*. So §4.1 and §4.2 below,
> and his 3A and 4A for them (§7), are a starting point, not a build order: this part comes back as a proposal of a few concrete
> options, each in plain words with what he would see in the village, and nothing here is built before his picks.

### 4.1 A match from shared days

- **What is noticed.** Each grown, unpaired villager remembers the free villagers they spent a day beside: **the same workplace
  that day, an evening at the tavern, a chapel service, midsummer, the midwinter fire** — and school, for the years before (the
  classmates of a 12-year-old count when they are grown). One count a pair: days shared.
- **What is kept.** Each villager's **three** strongest (`courtship_kept`): an id and its days. Saved and hashed (pairing reads
  it). Updated once a day, from where each spent it — never per tick, never a scan of everyone against everyone (CLAUDE.md's rule:
  the places already know who is in them).
- **The match.** At the year's turn a seeker pairs with the free one they have shared the most days with (ties: lowest id) —
  never kin, never their household, within the age rule (§3.1). **Someone who has shared no days with anyone free pairs as today**
  — *"a match their families made"* — so nobody waits longer than now (§0.1).
- **Said.** The card, while it is so: *"Sweet on Ren Mason — met working the barley field."* The log at the match: *"Agnes Cooper
  and Ren Mason, who met working the barley field, are to be wed."*

### 4.2 The wedding

- **When.** A day of its own in spring's first ten, per couple (D469's spread, as a household's day for a child): the couple moves
  in that day. ⚠️ A move up to ten days later than today: measured on his saves before it is typed (births, goldens).
- **Who comes.** Both families, and the neighbours whose homes are within `midsummer_reach_tiles` of the couple's door — to the
  door, or to the chapel if one stands. A day standing about it (`AtTheGathering`, midsummer's), then home as from work.
- **The ale.** One a guest from the nearest store that holds any drink, if there is drink; else it is said: *"There was no ale to
  be had."* Ale is a real good spent, so a wedding costs something.
- **What it does: nothing to any number** (contentment's rule, D797: one cause, one system). It is an occasion drawn and told.

## 5. Childhood (§4's item 16)

### 5.1 Tagging along

- **Who.** A child of **4** to 11, not at school that day, on a day that is not winter, and not ill.
- **With whom.** One parent, the one whose work that day is **nearest home**, if it is within `tag_along_tiles` (20) of the door.
  The child walks with them, stays at the work, and comes home with them — **real in the sim**: the child is where the map shows
  them, and the card says *"With Hal at the barley field."*
- **What it does.** A head start (Joe's pick 6A): a day at a parent's side counts a tenth of a day toward that trade, until grown.
  *(Read "⏸️ Joe's pick (§7, 6): nothing, or a head start" until D1373.)*

### 5.2 Gatherings

Children walk with a parent who goes to **midsummer, the midwinter fire, the chapel's service and a wedding** — **never the tavern**.
No comfort for them (contentment is an adult's). Counted in the crowd.

**✅ Built (D1373)**, but the wedding, which is §4's: a child of `tag_along_age` or more at their door, well and empty-handed, whose
parent of this house is on the walk to one of the three or there, goes too — **once each, as a grown-up goes once** (midsummer and the
fire a season apart, the chapel `chapel_every_days`), by the same walk to the same place, and stands the grown-ups' day there (the
service counts them; the fire's tales are told only to the grown, as before). The fire's own rule holds for them: nobody sets out who
would be dangerously cold on arriving. A child with no parent at home never goes.

**✅ Built (D1373)** — `BehaviorSystem.Family.cs`, the head start in `SkillSystem.HeadStart`; `tag_along_age` 4, `tag_along_tiles`
20, `tag_along_learning_percent` 10. Where building it said more than the words above, it is said here:

- **Asked where a rest at home would begin**, after every grown-up's errand from the door (the water, midsummer, the fire, the grave,
  the chapel) and before the tavern, so it never takes a child from school or from anything a grown-up does. **A pupil never goes:
  school is their day.**
- **"A parent" is the child's own** (`ParentIds`), living in the same house; an orphan taken in goes out with nobody — the house's
  grown-ups are not their parents. **"Their work"** is a trade held at a standing workplace, out on it now (`OutOnTheWork`: the walk
  there, the work, the load home); a laborer has none, so a laborer's child stays home.
- **"Nearest home" is the cost field's** (`TravelCost`, the reach midsummer's is measured by), the lower id on a tie; asked when the
  child sets out, so a child goes to whichever parent is out at their work then.
- **Walking with them is walking where they walk:** to where the parent's walk ends, then beside them — a third of a tile to one
  side, on their tile, never on them. **Home the tick the parent is off their work** — home, a rest, the tavern, anywhere — or winter
  comes, or the child falls ill or turns twelve; but for a tick spent eating, which comes before anything (`ActOne`).
- **The head start is the work, not the years:** each tick at a parent's side adds a tenth of a working tick
  (`skill_work_per_active_tick`, 150 → 15) to the parent's trade's `Work` — what makes a grown worker quicker (`MasteryOffFor`) and
  what mastery reads — and **nothing to `Ticks`**, the years a trade is held, which the panel, the songs and the records quote.
  Nothing is mastered as a child. Counted in `AtAParentsSide`, saved and hashed.
- **Said:** the card's line, *"with Hal at Eastfield"* or *"walking out with Hal to Eastfield"*; the page, *"As a child, out with a
  parent at their work: 40 days at forestry — a head start."* On the map a child is drawn with today's figures beside the parent,
  and goes in where the parent goes in — no new thing to paint.

### 5.3 Chores — a later slice

After 5.1–5.2 are played. A short list, each a row in the data at a share of an adult's rate, from 8, half days, never instead of
school: **minding hens** (the hen yard's eggs), **gleaning** (a reaped field gives a little more grain), **carrying water** for their
own house. Each touches the economy, so each is measured before it is typed.

## 6. Non-negotiables — and what would break them

| | Holds because | Would break it |
|---|---|---|
| §1.1 legibility | each rule is one sentence on a card; a match says where they met; a taken-in child says why and by whom | an *affinity* or *compatibility* score; a match the player cannot trace |
| §1.2 pace | nothing to click; no matchmaking, no adoption, no wedding to attend | a screen for arranging marriages |
| §1.3 no combat | — | rivals, jealousy, a duel over a match |
| §1.4 people | the story is the point | marriages as a breeding mechanic the player optimises |
| §1.5 generations | second families, stepchildren, a child raised by kin, a trade learned at a parent's side | — |
| §1.6 traceable | shared days are a fact (where each spent the day), not a personality | traits, moods, a random spark |

**Refused, said so they can be overruled:** personalities or attraction rolls; divorce; a player-arranged match; widows forbidden to
remarry by rule of age (the age rule only keeps partners near in age); a dowry rule beyond today's.

## 7. ✅ Joe's picks (the proposal in plain words: `family-proposal.md`, coordinator's notes)

✅ **Joe, 2026-12-22: *"all as recommended"*** — every pick its **A** (D1372). *(This heading read "⏸️ Joe's picks" until then.)*

| | Pick | Recommended |
|---|---|---|
| 1 | Second marriages | **A** a year's mourning, a partner within 10 years of age · B only widow with widow · C nobody remarries (as today) |
| 2 | Orphans | **A** taken in at once: grandparents, aunt or uncle, grown sibling, then the nearest house with room; siblings together · B as A, but only by kin (no kin: they stay) · C as today |
| 3 | How a match is made | **A** the free one they've shared the most days with; nobody waits longer than today · B as A, with a season of courting on the cards first · C lowest id, as today |
| 4 | The wedding | **A** a day of its own in spring, families and neighbours, ale spent, no effect on any number · B as A with a passing benefit (the minstrel's shape) · C a log line only |
| 5 | Tagging along | **A** real in the sim: 4–11, not at school, not in winter, with the parent working nearest home · B drawn only (the sim keeps them home) · C not yet |
| 6 | What tagging along gives | **A** a head start: a day at a parent's side counts a tenth of a day toward that trade, until grown · B nothing but the sight of it |
| 7 | Children at gatherings | **A** with a parent to midsummer, the fire, the chapel, a wedding; never the tavern · B as today |
| 8 | Chores | **A** later, its own slice: hens, gleaning, water from 8 · B never |
| 9 | The order | **A** widows and orphans → childhood (5–7) → courtship and weddings → chores · B his three in his order (14, 15, 16) |

## 8. Saved, hashed, drawn, measured

- **Saved and hashed:** `FormerPartnerIds` (with the year each ended); the shared-days list (three a villager); a child's tag-along
  parent while out (where the child is). The derived — who is kin, who could take in an orphan — never hashed (D335).
- **Goldens move** with every slice: pairing reads new facts, children stand somewhere new. Each re-taken only when proved by
  ablation, as trade's were.
- **Measured before typed**, on copies of his saves and fresh valleys (the harness): the mourning year, the age gap, the three kept,
  the wedding's ten days, the head start's tenth.
- **Drawn — everything you see is painted** (A561): a child beside a parent, a wedding crowd at a door or the chapel, and anything a
  wedding shows (garlands, a cask) are the art lane's to mock and paint; until painted they are stand-ins, listed *awaiting paint*.
  ✅ **A child beside a parent needed nothing new (D1373):** the child is the painted figure already (`art-inventory.md §6`, A93),
  standing a third of a tile aside, and work is read from where a person stands, by design — no working pose was added.

## 9. Tests (red-first, red-checked, counted — D326)

- A widow seeks after the mourning year, not before; only within the age gap; the house with children is kept; stepchildren keep
  their surname; the page lists both partners; the grave goes beside the partner they died married to.
- Orphans: taken in the day the last adult dies, by grandparents before aunts before siblings before neighbours; siblings
  together; no house with room — they stay, and the card says so.
- Courtship: shared days counted from the places, once a day; the match is the most days shared; no days shared pairs as today;
  never kin, never the household, never outside the age gap.
- The wedding: its own day; the ale spent, or *"no ale"* said; no number moves.
- Tagging along: never in winter, never ill, never at school, never beyond the reach; the child is where the parent works.
  ✅ **Written (D1373):** `ChildhoodTests` (out, beside, home when the parent is off; the five nevers; the head start the work and
  not the years; the reach and the nearer parent; saved and hashed), and one a gathering — `GiftsTests`, `MidwinterFireTests`,
  `ChapelTests` — a child going only behind a parent.
- Determinism stays green; the same seed, the same marriages.

## 10. Definition of Done (each slice)

Its picks built as written, guards red-checked, the four checks green, every new thing on the map a stand-in listed *awaiting
paint*, played by Joe on a copy of his save before it merges.

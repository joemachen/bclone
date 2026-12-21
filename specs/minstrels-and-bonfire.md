# Spec: The midwinter fire and the minstrel

> Status: **✅ BUILT, MERGED INTO `main` AND PUSHED: the fire and the minstrel (D1324, `1706609f`), nobody needing to eat for a season (§6.2, D1326, `364d7a2c`); all five calls answered (§12); PLAYED by Joe on 2026-12-19, and the fire made to burn ten nights at his word (§4, D1328, merged and pushed, `13e7e282`).** **🔨 Twenty nights since D1333, at his word again (*"2x longer"*), MERGED INTO `main` at his word (*"merge the slice"*) AND PUSHED, CI ✅ (D1340).** **✅ A spring in their step (§6.3, D1331) is MERGED INTO `main` AND PUSHED (`c8dbc6ed`, D1332): not played yet; looked at in a window, in stills.** **Pictures:
> ✅ painted (A537, §4.1, §5.1), MERGED INTO `main` at Joe's word (`b8ed49c2`, A539) and pushed (A540).** **The small picture in two windows (§5.2, A541): BUILT, merged into `main` at Joe's word and pushed (`3ae86718`, A546).** The songs are words only: one or two tunes without words are on the sound roadmap (`DESIGN.md` §4). The song's tenth does not show in what a village makes (§6.1); the season without hunger beside it does (§6.2).
>
> Joe, 2026-12-17: *"Minstrels/Community bonfire idea"* went on the list as `DESIGN.md` §4 item 9(c) (D1270). 2026-12-19: *"start minstrels
> and bonfire in a new session - they should be triggered by novel, innovative things (like the town square, for example). like almost
> easter egg-y."* And 2026-12-08: *"more innovative and novel triggers ... when multiple conditions are met"* (`gifts.md`).
>
> Neighbours: `gifts.md` (the boxes, the fountain and midsummer), `caravan.md` (Tobin, the visitor's shape), `tavern.md`, `morale.md`
> (worries and comforts), `chronicle.md` (the facts a song may use), `fire-and-blight.md`, `shelter-and-exposure.md`.

---

## 1. What they are

- **The midwinter fire.** For twenty nights in the middle of winter the village lights one fire on open ground, and the families near it come
  and stand round it. It is midsummer at the fountain, turned over to the dark half of the year. There is no building and no button.
- **The minstrel.** A traveller who walks in once in a long while, plays at the tavern for ten evenings, and walks on. The songs are about
  this village, made from its own chronicle.

Neither can be ordered. Each begins because of something the player did not set out to do (§3), and says afterwards exactly what it was.

## 2. What was measured, and on what

`tools/harness/ZzEggs.cs`, 2026-12-19, over copies of the newest save in each of his 254 folders. 70 of those are from a build too old to
open. The rest are **31 different villages of Year 10 or more, and 17 past Year 30**; "of 17" below always means those. Eight of the long ones were
also played on by eight years with nobody at the controls.

Two limits. **Parents and who-worked-where are complete only in five of the 17**, begun on recent builds: Elderwood (Year 74), Ravenscar
(70), Willowdale (66), Elderwood Wold (51), Ravenscar Kinggreen (35). And a save shows how things stand, not every day behind it, so a
count of something that comes and goes (an empty house, an open patch) is a floor, or is taken from the eight played on.

## 3. The triggers

### 3.1 For the fire

| | What sets it off | How it feels | In his villages |
|---|---|---|---|
| **A** ⭐ | **The woodpile nobody came back for.** A house has stood dark since before the winter, and the family's firewood is still stacked in it | Something left undone. Families do leave this game unhappy, and until now nothing ever came of the house | In **5 of the 8** played on, within eight years; in three of them a house stood dark for years. In Elderwood now: the Holts' (dark since Year 59), the Smiths' (63) and the Tanners' (66). **It would light this winter** |
| **B** | **Born on the longest night.** A child is born here on the middle day of winter, and every fire after is lit on that birthday | Pure luck, and a person to hang it on | **6 of 17**, the first child between Year 7 and Year 42. In Elderwood: Cypstone, Year 40 (and a younger brother or sister, Holvan, Year 52) |
| **C** | **The green nobody built on.** An open patch of grass with homes on all four sides | Closest to the town square: a shape on the map that you make by leaving it alone | A patch 3 by 3 with four homes round it: **11 of 17**, so too common. 5 by 5 with six homes: **1 of 17**. In Elderwood, 3 by 3 only |
| **D** | **The quiet night.** Everybody in a village of twenty or more is at home at once, one winter's daybreak | The prettiest on paper | **Never.** In 8 villages over 8 winters the fewest out at daybreak was 11 |

**Recommended: A.** It is the only one that turns a sad thing the game already does into a warm one, and it hands the fire its
first wood. It comes late (none of the three villages under Year 60 that were played on had a
house dark for a whole year), it cannot be planned, and it explains itself in one sentence.

Tried and dropped: *the founders' cart still standing when the last founder dies* (pulled down in **all 17**); *somebody
frozen within sight of a door* (1 of 17, and a cruel way to get a party).

### 3.2 For the minstrel

| | What sets it off | How it feels | In his villages |
|---|---|---|---|
| **A** ⭐ | **The name that fits the work.** Somebody has done the work their surname was first given for, five years in all: a Smith at the smithy, a Baker at the oven. And there is a tavern to sing in | A joke the game has been sitting on since the first Baker was sent to mine iron. The new family shields already picture the trade | **6 of 17**, from about Year 25 on: Kynoth Mason quarrying, Yanfast Carpenter, Eveth Smith, Jesren Wood splitting wood. At three years it would be 9 of 17, but three years is one ordinary turn at a trade. Elderwood: **not yet**. Kenron Weaver was 15 years a smith |
| **B** | **Three generations at one trade.** A grandchild puts in five years at the work a parent and a grandparent each did | Slow, and about a family | **2 of the 5** whose family records are whole |
| **C** | **A tavern with a name.** You have called the tavern something of its own | The most easter-egg of them: one thing you never thought to do | **None of the 13 that have a tavern** has renamed it, though he does rename granaries and farms, and one barn is *Ranch Dressing*. It would never happen until a hint sent him to it |
| **D** | **The pair who went together.** A couple who grew old here die of old age within two seasons of each other | A ballad, and the saddest | **1 of 17** (Penron and Darwyn Potter, 34 days apart) |

**Recommended: A.** It makes the player look twice at names they have read a thousand times. It needs two things at once (somebody at the
right work, and a tavern), as he asked. The old words are explained when it happens: *"A hayward is the old word for whoever minds the herd."*

**It can be forced**, as Joe saw: a person's card can keep them to a trade, so a player may put the Smith at the smithy and wait five years. Recommended: let it count. Working
the riddle out is the game of it, as laying out the town square is. Nobody is kept to a trade in any of the 17 today, so none of the six came about that way.

Tried and dropped as triggers: *a child of all four founders* (**all 5** villages that can show it, always in Year 22 or 23: not a
surprise); *died on their birthday* (everybody who dies of old age does; it is how the game counts years). The first, with B and D, makes good songs instead.

**The names that count** are the 19 rows of `trade_names` in the config: the name, the trades it fits, *"who really does …"*, and what is said of an old
word. A modder may add to them. The trade's own word: Baker, Brewer, Carpenter, Forester, Mason, Miller, Potter, Sawyer, Smith. The old word for it: Mason
(quarrier too), Wright and Wainwright (carpenter), Weaver and Draper (tailor), Hayward (herder), Thatcher (builder), Fletcher (hunter), Wood
(woodcutter, and forester), Field (farmer), Rivers (fisher). *Clark was dropped: a teacher's trade grows no skill, so there are no years to count.* Either
the name they carry or the one they were born with. The five years are the years the person's own page shows.

### 3.3 Linked, or separate

**Separate.** If the fire had to come before the minstrel, the second would stop being a surprise. They meet in one place only: a minstrel
who comes after a fire may sing about it.

### 3.4 A hidden thing in a game that hides nothing

`DESIGN.md` §1.1 says the player can always see why. The fountain keeps that by showing its list on Lore from the start. An easter egg
cannot. Three ways:

1. ⭐ **A riddle.** Each has one line on Lore's *Gifts* band from the start, marked with *?*. The fire's: *"The wood is cut already. Nobody is
   coming back for it."* The minstrel's: *"A family name, and somebody who bears it doing the work it was first given for."* (*"A name, and somebody doing …"* until D1328: Joe kept a Strong
   at the kiln seven years before he saw it was the surname's own trade.) You know there is something to
   find and roughly where to look, and not what it gives.
2. **Nothing at all** until it happens. The purest surprise. A player who never meets one never knows, and he might take it for a fault.
3. **The whole list**, as the fountain does. The clearest, and no longer an egg.

**Recommended: the riddle.** With any of the three, once it happens the game is as plain as it is anywhere: the message names the person, the house and
the years; the Lore entry then shows what did it for good; the chronicle records it. Nothing is rolled: the same village gets the same
thing on the same day. It never gives anything *secretly*, so the rule that holds is "always traceable", a little later than usual (D91).
⚠️ This is an exception to the letter of §1.1, his to allow. The riddle is as far from it as the spec would go unasked.

## 4. The midwinter fire

- **When.** The middle twenty days of winter (days 6 to 25), every winter once it has been found. The first is the first midwinter the
  trigger holds. Five days until Joe played it, 2026-12-19: *"the fire should last a little longer - people dont have to stay at it longer,
  but make it last 2x as long"* (D1328). Nobody's stay changed, and the wood is the same forty, burned slower.
  On his Elderwood people were still arriving on the fifth night, so the longer fire has more at it and not empty nights (D1328's table).
  Ten until he played Stonebridge, 2026-12-20: *"make the bonfire last even longer. 2x longer."* (D1333). The stay and the wood are
  unchanged again; each person still stands at it once a winter, so its later nights are quieter (on ten, the last three had one to four).
- **Where.** The village chooses: the open 3 by 3 patch of grass with the most homes close by, looked for once a year, on the day. All 31
  villages have one today. It is never marked off: build there, and next winter's fire is somewhere else. No open patch near enough: no fire.
- **Who comes.** Every working-age adult whose home is within twenty steps, as at midsummer: 21 of Elderwood's 36 homes (twelve steps would give 13).
  They go when they would have rested at home, stand for a day, and go once each winter. No work is dropped for it.
- **Nobody catches cold.** The fire warms whoever stands at it as their own hearth would. The walk there is winter's, so nobody sets out who would be
  dangerously cold when they arrived.
- **What it burns.** Forty firewood in all, under two cabins' winter. **The dark houses' stacks first**, then the stores.
- **⛔ It can never cost a warm home.** The stores' part uses the forge's rule: if any home is still short of its winter wood the stores give nothing, and
  with no stack to burn either there is no fire that year. His villages hold about a thousand firewood at midwinter and not one home was
  short in the 64 midwinters played on, so this will be rare. Nothing is said when it is skipped except on the Lore entry: *"No fire last winter: the homes needed the wood."*
- **It cannot spread.** Fires here start at a hearth in a dry summer. This is open ground in the snow.
- **The stack.** Burned only from a house dark since before the winter began, and never while somebody lies there waiting for a grave. A couple who later move into the
  house stock it from the stores, as now.

**What is said**, the first time, with the game stopped once so it is not missed at 4×:

> **A fire at midwinter.** The Holts left the valley in Year 59, and their wood was still stacked where they left it. Tonight the neighbours carried it out to the
> open ground and lit it. Karfast Grove, the oldest here at 73, put the first light to it. They mean to do it again next winter.

After that a fire never stops the game. Each winter's is one line in the village log.

**As built.** Built on while it burns, it is put out the next day and the log says so. On the map: a round patch of scorched ground till spring, and while it burns, flames
and a light round it, faint by day and strong by night. Somebody whose way leads through the flames is drawn stepping round them.

### 4.1 How it looks (A537)

Joe, 2026-12-19: *"Yes, paint them"*, then *"paint in photoshop and use the watercolor style"*, *"the medieval watercolor style"*. `VillageMap.Bonfire.cs`,
the paintings in `textures/buildings/bonfire/`. View only.

- **It burns down over its nights** (ten when painted, twenty since D1333 — the look goes by its share of them, so it scales): a tall stack of logs; settled and charred from the third or fourth; a low heap of embers from the seventh or eighth. The flames sink with
  it, from 1.3 tiles to 0.6. Each age fades into the next, so nothing changes at a stroke; the last half day it dies to nothing.
- **The flames** are a loop of sixteen painted frames, nine a second on the people's clock: still while paused, never more than half as fast again. No smoke and no sparks, to keep it one thing.
- **The light** is a soft pool 3.4 tiles round, faint by day and strong by night, and two thirds as strong on the last night as on the first.
- **The ring** is round and scorched, two tiles across, with ash in the middle and burnt log ends once the fire is out. It fades over winter's last three days. Buildings cover it.
- **It stands among the people**: whoever is north of it is drawn behind the flames, whoever is south in front.

## 5. The minstrel

- **The first visit** comes the spring after the name fits. The game stops once, as for Tobin. The message says who drew them: *"They heard in three villages of a
  Smith who is really a smith, and walked over to see."*
- **They stay ten days and play each evening the tavern is open.** Whoever spends an evening there hears them. People go about every five days, so nearly
  everybody within the tavern's reach (about nine in ten adults) hears them once.
- **They ask for nothing**: an ale and a place by the fire, which the tavern already pours. No trade, no price, no greeting to remember.
- **They come again** every 6 to 10 years, the gap fixed by the village's seed as Tobin's is. That is five or six visits in a village's long life.
  Never in a season when Tobin is here.
- **No tavern, or nobody to pour:** they wait for one. The visit is not lost and nothing counts down; they come the first spring there is a tavern open.
- **Not a settler.** They come whether or not bands are switched off, never count in the village, never fall ill, never age, as with Tobin. One traveller, always the same, with a name of
  their own from the config (*Perrin*, until he says otherwise).

### 5.1 How they look (A537)

`VillageMap.MinstrelPainted.cs`, `textures/people/minstrel.png`: one sheet, the same traveller always. A tunic in two halves, teal and saffron, with a cut hem; hose the other way about; a
pale cape, a broad teal hat with a long plume; a lute. Nobody in the village wears two colours, a plume or a lute, and Tobin is a blue gown beside an ox wagon.

- **On the road** the lute is on their back: two steps each toward us, away and from the side. **At the tavern's door** they play it and sing, a strum every 1.2 seconds, 24 seconds of song and
  4 of rest. The note in the bubble is `icons/moments/song.png`.
- The villagers' proportions and their own shadow, sway and night tint.
- ⭐ **Notes rising while they play (A553, Joe's Stonebridge notes, 2026-12-20: *"while he's playing, we should see musical notes coming out of him - not the full speech bubble, but something visible"*).** `VillageMap.MinstrelNotes.cs`, `textures/people/note_quaver.png` and `note_crotchet.png` (96 square, the teal of A537's note): three notes in the air at once, a quaver and a crotchet by turns, each rising from the lute over 3.6 seconds, swaying, turned a little, faded in and out over a pale wash so it reads on grass, snow or a roof. Born only while a song is sung, none in the 4-second breath, on the people's clock as the strum is. The bubble still shows while there is a song to choose, and the notes then rise beside it, not behind it. With the watercolour off, none. The probe's `fire and minstrel:` line checks the paintings, the breath and the spacing.

### 5.2 Their small picture, in two windows and on their alert (A541, A543)

Joe, 2026-12-20, to *"a small picture of Perrin in the song window or by their Lore entry?"*: *"yes and yes"*. `VisitorPortrait.cs` (`MinstrelPortrait.cs` until A542), `textures/people/minstrel_portrait.png` (384 square): the
map's traveller half length, playing and singing, in a madder roundel with the plume over its edge.

- **The songs' window:** 112 across at the head, beside who drew them and what the songs do. The carter has its pair at the head of his wares (A542, `caravan-art.md §11`): one row builds both.
- **Lore:** 76 across at the right of the band, when the pointer is on their entry. ⛔ **Only once they have come.** Until then the entry is the riddle (§3.4), and a picture would answer it.
- **The alert on their first visit** has their face beside the words, 52 across (A543, `caravan-art.md §12`).
- The band never grows (`lore-panel.md §3.5`). In the season the songs last, a long name that was a trade can want more lines than it has beside the picture: the words are then a point or two
  smaller, and only then.

## 6. What each gives

⚠️ **Turned over by Joe, 2026-12-19:** *"instead of easing something, can they offer a different kind of temp benefit? something novel and
innovative?"* The first draft had each ease any one worry for a year, as the tavern, midsummer and the chapel do. That is out, with its two new comforts (§10).
**His pick of these is open:**

| | What it gives | What his saves say |
|---|---|---|
| **The fire** ⭐ **The old tell the young** | Everybody aged 12 to 24 who stands at the fire hears one master talk about their trade, and for a year learns that trade twice as fast, as if working beside that master. Their page says whose story it was | Elderwood has 17 young people and 23 masters living; Willowdale 28 and 17 |
| The fire, else: **somebody comes home** | Each fire may bring back one person who left unhappy | Only 6 of 17 villages have ever lost anybody that way (Elderwood 20, Ravenscar 22) |
| **The minstrel** ⭐ **The song that sticks** | The minstrel sings three; you choose the one the village goes on humming. For a year the trade in that song works a tenth faster. No choice made: the minstrel's own favourite | Every trade with a master has a song to choose |
| The minstrel, else: **the song goes ahead** | The song you choose is sung down the road, and within a year somebody practised in its trade comes up the valley because of it | Needs a spare bed |

Considered and dropped: *embers carried home, so hearths burn no wood for the rest of winter* (every village has about a thousand firewood spare; nobody would
notice); *a technique that has been sung can never be forgotten* (none of the 17 has lost one).

Each says so plainly while it lasts, on the person's page or the trade's, and where it came from. A tenth and a doubling are first numbers, to be measured on the eight villages.

**His answer, 2026-12-19** (*"yes build it"*, to the two starred): **the old tell the young, and the song that sticks.** As built:

- **At the fire.** Anybody from 12 to 24 who reaches it hears one master who lives within its reach: of their own trade if there is one, else of another they have not
  mastered. For a year they learn it as if working beside that master; a real master beside them adds nothing on top. Their page says whose story, of what, and until when.
- **The song.** A chip at the top, *"Perrin is singing at the tavern — choose a song"*, opens the three, each saying what it does. Not chosen by the time they leave: the first. The
  trade's card says it while it lasts. Never quickened, so never offered: carrying, the tavern, the chapel, the hives, the trading post and the cemetery.

### 6.1 What it came to, measured

`tools/harness/ZzCustoms.cs`, ten years on from copies of the eight villages, with both on and with both off, nobody at the controls:

- **The fire lit in 3 of the 8** (Elderwood its first winter, Orwin's in its second, Willowdale in its sixth) and burned every winter after. 10 to 33 stood at it, and 3 to 20 young people were
  learning from a story at the year's count. Nobody was ever dangerously cold on the way. (That no home is ever short for it is held by a test.) Masters made in ten years: 13 against 10 in Elderwood, 3 against 3, 12 against 14. No clear gain in so few.
- **The minstrel came to 4 of the 8**, twice to Willowdale. A fifth had the name (Jesren Wood) and no open tavern in ten years, so they waited, and Lore says why.
- **Nothing got worse**: people, deaths, food and firewood the same within the ordinary wobble. Two villages that met neither played out identically.
- ⚠️ **A tenth faster is too small to see in what a village makes.** Each of eight trades hummed for three years in all eight villages made between 2.8% less and 6.5% more than with no song; at a
  quarter faster, between 5.2% less and 6.5% more. Both are the wobble between one village and another, which is ±20%. The stroke itself is a tenth quicker, to the tick (a test says so);
  what a trade makes in a year is set by store limits, the season and the walk. So the song is a kindness and not a lever. *Joe's to judge in play.*

### 6.2 Nobody needs to eat for a season (D1326)

Joe, 2026-12-19: *"could the minstrel benefit be that people dont need to eat for X amount of time?"*; tried on copies of his villages at ten days and at thirty, and put to him with the
tenth faster kept beside it: *"Yes, a season"*.

- **From the first evening they play, nobody in the village grows hungrier for `song_fills_days` (30).** One date for the whole village, on the minstrel's record, so a baby born in it and a newcomer
  are not hungry either. It comes with the visit, songs or none, whatever is chosen; the tenth faster is still the choice's.
- ⛔ **Whoever is hungry when they begin is as if they had just eaten** (one meal's worth off, the starving's count cleared). Hunger that only stopped rising would leave the starving to starve
  while the screen said nobody was hungry; and everybody set to nought would have the village sit down to eat as one thirty days on. Each goes on from where they were.
- **What bread gave keeps**: a belly full of loaves (`food-chain.md §3.2`) does not count down while the songs last. Nobody takes a supper from the tavern's pot; they still sit the evening.
- **It is said** (§1.1, for it is the one thing here with no cause but a song): in the box that stops the game; in the log when it begins, to the day it ends, and when the songs wear thin; in the songs'
  window; in Lore; on everybody's card (*"Full of Perrin's songs — no need to eat for another 12 days"*); and under the food figure, where a player looks when the food stops falling.
- **Health is not touched**: a season of fewer than three meals is not read (`health_read_min_meals`).

**Measured** (`ZzCustoms.FullOfSong`): copies of his eight villages made full of song on the 11th of spring, both customs off, one run each; food held against the same village untouched:

| Village | People | Food after a season, untouched | Full of song | After a year | Meals in the year |
|---|---|---|---|---|---|
| Millbrook | 41 | 9,721 | +1,615 | +1,088 | 1,120 → 859 |
| Ravenscar (Kinggreen) | 51 | 9,240 | +99 | +771 | 1,441 → 1,080 |
| Ravenscar (pine) | 75 | 11,505 | +955 | −293 | 1,756 → 1,317 |
| Orwin | 83 | 7,680 | −382 | +206 | 2,254 → 1,665 |
| Elderwood (oak) | 89 | 11,620 | +1,590 | −142 | 2,107 → 1,584 |
| Elderwood (wold) | 89 | 10,518 | +2,359 | +323 | 2,468 → 1,840 |
| Ashbourne | 101 | 19,841 | +1,701 | +3,473 | 2,821 → 2,115 |
| Willowdale | 142 | 17,593 | +2,355 | +399 | 3,859 → 2,851 |

About seven meals each, a quarter of the year's eating. It shows in six of eight at the season's end; where it does not, the village brought in less while its stores were fuller. Most of it is gone by
the next spring: a lift, not a lasting change. Nobody more died. At ten days (tried first) it showed in five, and in Orwin went the other way.

### 6.3 A spring in their step (D1331)

Joe, 2026-12-19, after playing it: *"i think we should increase from +10% boost. can we do something like "eliminate cost of walking for 1 month"?"* Offered a quick walk you can see, or no walk at all (people would
blink from place to place): *"yes, faster walking is the boost for the minstrel, like you said, a spring in their step"*.

- **From the first evening they play, everybody in the village walks `song_walk_times` (2) as fast for `song_walk_days` (30)**, beside the season without hunger. One date on the minstrel's record. It comes with the visit,
  whatever is chosen. The chosen song still quickens its trade by a tenth for a year beside it (§6): *"Keep it too"* (Joe, 2026-12-20).
- ⛔ **The pace, never the price.** A tick's walk is twice as long; what ground costs to cross is not touched. So no flow field is cleared, and catchments, the choice of a store and who takes which work stay as they were:
  nobody goes further afield for it, they are only back sooner. Somebody who turns for home before the cold turns when they always did, and has time over.
- **Who is in it:** everybody who lives here and walks, whatever they push, carry or tend: children, the herdsman, a hand with a cart. **Who is not:** the minstrel, Tobin, a band walking in, a family walking out (each on a road of their
  own), and beasts and boats.
- **Work takes as long as ever**, and the ground is worn by the same steps. More journeys in the season tread it more: people cover half as much ground again.
- **A walk under way** when it begins or ends goes on from where it is; only the ticks after it are quicker or slower.
- **It is drawn as a quick walk.** A tick of it can be 3.3 tiles on cobbles and go round a corner or two, so the sim remembers where they turned and the view goes that way at one pace, not straight through the wall. The feet go up to
  3.6 steps a second, against 2.4 (`villager-animation.md §1.2`). How far a move may be and still be a walk doubles only while it lasts.
- **It is said** wherever the season without hunger is, in the same breath: the box, the log at its start and end, the songs' window, Lore, and everybody's card; not under the food figure.

**Measured** (`ZzSpring.cs`): copies of his eight villages, the season without hunger in every arm, the season begun on five different days of one spring and averaged, both customs off. The eight together, a village's average:

| In the season | Ordinary walk | Twice | Three times |
|---|---|---|---|
| Of everybody's time, spent walking | 52% | 43% | 37% |
| Journeys | 512 | 741 | 882 |
| Goods made, not food | 520 | 780 (more in 7 of 8) | 903 (8 of 8) |
| Food made | 1,940 | 3,049 (8 of 8) | 3,497 (8 of 8) |
| Food held at its end | 13,627 | 14,930 (8 of 8) | 15,405 (8 of 8) |
| Sites waiting | 1.8 | 0.9 | 0.6 |
| People | 84 | 84 | 84 |

**Twice, then.** It shows: half as much again made and carried, and half the building left waiting. Three times as fast adds only a fifth more journeys to that, and on cobbles would be five tiles a tick, a slide and not a walk.

⚠️ **A year on it is nearly gone**: at twice as fast, 9% more journeys and 5% more goods over the whole year, food made up 1.5% and food held up 1.5% (more in four of the eight), the same people. Like the season without hunger it is a lift and not
a lasting change. How much a village gets differs: Ashbourne made more than twice the food in the season, Elderwood (the wold) a seventh more. Millbrook made fewer goods and more food.

## 7. What the songs may say

**The rules.**

1. **Only what the chronicle holds.** Names, years, trades, pairs, children, what was worked out, what was built, dry years. Nothing is invented.
2. **Kind.** A song may tease a name. It never mocks a person.
3. **The dead are sung by name** once they have been gone a year, for what they did. How they died is said only if it was old age or illness, and gently.
4. **Never sung:** the death of a child; anybody who starved, froze or burned; a family that left unhappy; a body waiting for a grave.
   The hungry year itself may be sung, without its dead.
5. **Four lines each.** The verses are written by hand, one for each kind of thing, with the names and years set in. The first song of the first visit is
   about whoever drew them. After that, the newest thing not yet sung. Never the same song twice.
6. **How many.** About two dozen verses written by hand to start, two for each of a dozen kinds of thing. Three new songs a visit, filled in with what has happened by then,
   so fifteen to eighteen in a long village's life and no two villages alike. The same village always gets the same songs.
7. **No recording for each.** The game has no sound at all yet. When the sound pass comes, one or two tunes without words serve every song.
8. The songs are kept in the chronicle, on a *Songs* page that appears with the first visit, newest first. The visit is a line in the valley's history. On the map, only a
   note in a bubble over the minstrel while they play.

**As built:** 24 verses, two for each of twelve kinds (`song_verses`): the name that fits, the founders, the eldest, a long time at a trade, the first master, something worked out, three of
a family at one trade, two born the same season who paired, somebody who came by letter, two who went together, a house of five children, and the fire. A verse may use only its own kind's facts; the loader refuses one that does not. The
verses below were the first drafts; the config has the ones in the game.

**From his own Elderwood, Year 74.** Every line can be checked against its chronicle.

> *Four came up the valley with a cart and little more,*
> *Mabtie, Ashstone, Elstead, Alddale, and a winter at the door.*
> *The last to go was Mabtie, after five-and-fifty snows.*
> *There's ninety-five by firesides now, and that's how a village grows.*

> *One-and-twenty years went Ashstone Green to gather in the wood,*
> *And came home with a way to make the patches come back good.*
> *So when you fill a basket where a basket's filled before,*
> *It's Ashstone Green you're thanking, and there's always a little more.*

> *Kynbel came by letter, and by letter Silan came,*
> *Two summers in between them, and they took a single name.*
> *One worked out the remedies, one set the cobbles down,*
> *So it's thanks to both the Chandlers you walk well about the town.*

> *In the winter of Year Forty there were two new cradles rocking,*
> *Cypstone's with the Marshes, and the Carters had another.*
> *Come Fifty-nine the two of them were at one door, and knocking,*
> *And three have used a cradle since, the one and then the other.*

And the one that draws the minstrel, from Ravenscar (Year 70), where it has already happened:

> *There's Bakers never baked a loaf and Millers with no mill,*
> *And half the Masons I have met could never lay a stone,*
> *But Eveth Smith's the smith here, and is at the anvil still,*
> *So I walked the valley over for a name that fits its own.*

## 8. Keeping the pace (§1.2)

Nothing expires, counts down or asks to be kept up. A missed fire costs nothing and is not reported. The minstrel waits for a tavern for ever. Each stops the game once
in a village's life. No alert, no goal, no progress bar.

**On the map, as little as can be** (he cut the family shields from it: *"too much visual clutter"*): the fire for five days a year, and a ring of scorched ground that fades by spring.
One walker for ten days every several years.

## 9. When a village dies

Both customs go with the last person; a visit under way ends. A band that settles the empty valley starts with neither found, and may find both again. Houses already dark when
the band arrives do not count as a woodpile left behind.

## 10. Saved state, old saves, determinism

- **Saved and hashed, sparsely** (a village that has found neither hashes as today): the fire found, its year, the house and family that gave it, this winter's spot and wood burned; the minstrel drawn,
  by whom, next visit's year, the visit under way, which songs are sung. What each gives (§6), who holds it and until when.
- **Asked seldom:** the fire once a year, on the first of the five days; the name once a season, where the gifts' boxes are asked; the patch once a year. Nothing per tick.
- ⛔ **Anything the sim now decides by must be hashed in the same commit.** Years at a trade are (the skills). When a family left, and the birth name, must be checked before they are used.
- **Switches** `midwinter_fire` and `minstrel_comes`: off in the code's defaults, on in the shipped config, as `carter_comes` is. **Goldens:** the fixtures run the defaults and must not move. The shipped-config goldens may; each
  move is explained in the log.
- **Old saves** load with neither found. The past counts where the save knows it: a house dark for years lights the next midwinter, and somebody with five years at the work of their name draws the minstrel next spring.

**As built:** nothing draws a random number; everything is a hash of the seed. A surname is in the fingerprint only while `minstrel_comes` is on, because the sim now decides by it. Seven shipped values moved, and
by taking each thing out in turn the whole of it was shown to be the surnames and the minstrel's own record: nothing plays differently (D1324).
The season without hunger (D1326) is one date on the minstrel's record, hashed only while it runs; a save from before it opens with none, and a minstrel already playing in one fills nobody until next time.
The spring in their step (D1331) is another such date, kept the same way. Where somebody turned within a tick is for the view alone, and neither saved nor hashed.

## 11. Build steps — all four done (D1324)

1. The fire: the trigger, the spot, the nights, the wood, what it gives; its words, Lore entry and chronicle line. Placeholder pictures: the flames and scorched ground already in `textures/buildings/fire/` *(painted since, A537)*.
2. The minstrel: the names' column, the trigger, the visit, the calendar, what it gives; words. Placeholder: an ordinary villager figure *(painted since, A537)*.
3. The songs: the verses, the order, the chronicle page.
4. The eight-village measurement of §6, and a look in a window on a copy of his save.

**Tests first**, each red-checked: the trigger fires on the state and not one short of it; the same seed gives the same day; no home is ever short for the fire, and no villager ends it colder; a body in the house keeps the
stack; building on the spot moves the fire; no tavern holds the visit for ever; never beside Tobin; every fact in every verse traces to a record; the never-sung list; save and reload mid-fire and mid-visit; an empty valley; an old save; determinism.

**Art:** ✅ the fire and its ring (§4.1), the minstrel's figure and lute (§5.1), the note over the tavern: painted (A537), merged into `main` (`b8ed49c2`, A539) and pushed (A540).

## 12. Joe's calls

| | The call | Recommended | His answer, 2026-12-19 |
|---|---|---|---|
| 1 | What lights the first fire (§3.1) | **A**, the woodpile nobody came back for | asked for it explained again; then *"yes build it"* |
| 2 | What draws the minstrel (§3.2) | **A**, the name that fits the work | *"i like your minstrel idea pick - although that can be forced"* |
| 3 | What Lore shows beforehand (§3.4) | a one-line riddle | *"i like your riddle concept"* |
| 4 | What each gives (§6) | the old tell the young; the song that sticks | not a comfort: *"a different kind of temp benefit"*; then *"yes build it"* to both |
| 5 | Whether the songs sound right, and the never-sung list (§7) | as written | *"the song sounds good"*; and *"add a note to the future audio roadmap"* for the wordless tunes: done (`DESIGN.md` §4) |

Defaults he may overrule at any time: ~~five~~ ~~ten~~ twenty nights (his, D1328, D1333; the built-in default ten, for its fifteen-day season — D1335), twenty steps, forty firewood; ten days, every 6 to 10 years; the game stops once for each; the name Perrin; no building for either.

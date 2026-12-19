# Spec: Family sigils

> Status: **🔨 BUILDING on `slice/family-sigils` (cut from `main` at `442a45cc`), Joe's calls answered 2026-12-19: all four as
> recommended** — *"lets try it with your recos, and ill judge the in-game look. my initial thought was just on the family tree-related
> stuff and on the villagers' personal windows - and maybe the color affected their clothing color - but i'd like to see your recos too."*
> So two things join the spec: a Settings tick for the shields on the houses (§7) and the family's colour on the cloaks (§6a).
>
> Joe, 2026-12-17: *"Flags/sigils for households/family lines"* (`DESIGN.md` §4, item 9(b), D1270); 2026-12-19: *"start family sigils
> in a new session"*.
>
> Neighbours: `names-and-birthdays.md` (whose surname a couple carries, D467), `family-tree-art.md` (the ribbons and the line's
> banner), `chronicle.md` (the People page), `nomads.md` and `library-borrowing.md §5.3` (newcomers' surnames), `building-roofs.md`
> and `view-speed.md` (the house's kept drawing, D1313).

---

## 1. What it is

One painted shield a family. It stands by the door of every house the family lives in, and beside the family's name wherever the game
writes about them. You look at a street and see which houses are kin, and you meet the same shield in the family tree.

It is a mark. It gives nothing, costs nothing, needs no building and unlocks nothing (`DESIGN.md` §1.1).

**There is already a family mark, and this grows out of it.** `PersonTree.LineOf(surname)` hashes the surname into one of eight colours,
used on the ribbons' tails and the line's banner. In his Elderwood (Year 74) 10 of the 18 living families share a colour with another.
The sigil replaces that colour; it does not sit beside it as a second, different one (§5).

## 2. What his saves say

The newest save in each of his 254 folders, read from copies (2026-12-19).

| The village's age | Living families with a home: median | most |
|---|---:|---:|
| Years 10–24 | 3 | 4 |
| Years 25–49 | 7 | 15 |
| Years 50–79 | 18 | **22** (Willowdale, Year 66, 39 homes) |
| Year 80 on (mostly older villages, few nomads) | 5 | 6 |

- **The most families one valley has ever had is 25**, living and gone together.
- Elderwood, Year 74: 36 lived-in homes, 18 families. The Greens have 8 homes, the Carters 3, the rest one or two. Three houses stand
  empty (Tanner, Holt, Smith).
- Old Hollowmere, Year 93: Potters in 12 of 24 homes. A closed village can be one surname behind every door. The sigils tell that truth.
- **In 45 of the 54 saves past Year 40, strangers have arrived carrying a died-out family's name**, one to four times each. In
  Elderwood: Oakes (Year 36), Tanner and White (Year 42), Day (Year 51). §4.4 is about this.

## 3. What a line is

**A line is a surname.** The game already says who carries one, so the sigil needs no rule of its own:

- A couple's home takes the **older partner's** surname (D467), and so do both partners and their children. The sigil goes with it.
- A grown child who pairs and moves out carries the sigil to the new home, if theirs is the older partner's name. Otherwise the new home
  is the other family's, and so is the sigil.
- A renamed household (`GivenName`) keeps its sigil: the rename is a label, not a new line.

**Who they were born to is not lost.** `Villager.ParentIds` are kept, so a person's page can say *"born a Grove"* with the Groves' small
shield beside it, read from the parents' surname. Nothing new is stored.

*Considered: the two families halved on one shield.* It was really done. It is twice the drawing on a mark 15 to 20 pixels wide, each
house becomes its own one-off, and *"which houses are kin"* stops being a glance. It is also a second rule to learn beside the name on
the card. **His call 2**; picture 5 shows both at map size.

*Considered: a small difference for each younger branch.* Left out. It cannot be read at his zoom.

## 4. The cases

1. **Newcomers.** A band's families and kin who come by letter already arrive with surnames of their own, so they bring their own sigils.
   Relatives by letter who live in somebody else's house live behind that house's shield. If one of them pairs and is the older, the new
   home carries theirs.
2. **A household dies out or leaves.** The house stands empty, drawn faint, until a couple moves in. **Its shield stays by the door, as
   faint as the house.** When a couple moves in, the house takes their name (`BecomeTheFamilyOf`) and their shield; the kept drawing's
   cross-fade (A388) turns the old one into the new.
3. **The last of a line dies.** Nothing is removed. The shield stays in the chronicle and the family tree with their names.
4. **A name comes back with strangers.** Today newcomers may be given any name no *living* household carries (`SurnameNobodyCarries`), so
   a died-out family's name, and now its shield, could arrive on a cart of strangers, and the chronicle would show them as one family.
   **Recommended:** newcomers take a name nobody in this valley has ever carried, while there is one, and only then one whose family is
   gone. The re-founding already does this (`RefoundSurnameFor`). There are 60 names and no valley has used more than 25. It also covers
   an unpaired letter-kin living under another family's roof, whose name today's rule misses. **His call 4.**
   - In a save where a name has already come back, both families share the one shield. Nothing is renamed.
5. **The whole village dies and is re-founded.** The founders' names are new already, and so are their shields. The old families keep
   theirs in the chronicle.

## 5. What the shield looks like, and how a family gets it

**Recommended: the picture says the name.** The Coopers have a barrel, the Carters a wheel, the Brooks waves, the Frosts a snow
crystal. Medieval families did this whenever their name allowed it (*canting arms*). Two things follow:

- **You can learn them without being told**, which is the point of a mark you see a hundred times a year.
- **Two families can never be alike**, because two families never have the same surname. Nothing is dealt, so nothing can clash, and
  nothing is stored.

It also means the Coopers have the same barrel in every valley. The brief asked for sigils chosen from the seed, and this is a change from
that. *The other way:* each valley deals its families a shield from a pool by a hash of the seed and the surname, walking on to the next
free one when two would match. Every valley is then different, the picture says nothing about the name, and the order families arrived in
decides who walks on, so either it is saved or the tie is broken from the chronicle each time. **His call 1.**

**A shield is a row** (`family_sigils` in `data/sim.config.json`, beside `household_names`): the surname, the picture, the field's colour,
a second colour, and how the two are parted: plain, halved upright, halved slantwise, a band on top, a foot, or a border.

- **No two rows may have the same field, second colour and parting.** With ten colours and five ways to part them there are 235 different
  fields (not counting the two colours swapped) for 60 names, so two shields differ even where the picture is too small to make out. The loader refuses two rows alike, two
  rows for one name, and a picture or a colour that does not exist.
- **The colours:** today's eight line colours, so most of the tree keeps its look, with a near-black `#3a322c` and a gold `#b98322`.
  Pictures in cream `#f3e4bf` with the tree's ink line `#1e140c`: the woodcut look of `family-tree-art.md`.
- **A modder's surname with no row** gets a plain field, its colour hashed from the name as today, and its first letter. A modder's own
  row is a name, a picture and colours. A new picture is a PNG in the folder.
- **The field's colour becomes the family's colour** on the ribbons and the banner in place of the hashed one. Some families' ribbons
  change colour; the Greens' purple becomes green.

The 60 pictures. The 24 in bold are drawn as placeholders.

| | | | |
|---|---|---|---|
| Thatcher: sheaf | **Cooper: barrel** | Mason: square and dividers | **Weaver: shuttle** |
| Chandler: candle | Fletcher: arrow | **Smith: anvil** | **Miller: mill sails** |
| Carpenter: axe | Wright: mallet | **Tanner: hide** | Fuller: folded cloth |
| Forester: horn | **Baker: loaf** | Brewer: tankard | **Hayward: fork and rake** |
| Pinder: gate | Sawyer: saw | Wainwright: cart | **Potter: jug** |
| **Carter: wheel** | Skinner: rabbit | Draper: shears | Clark: quill |
| **Hill: hill** | Wood: log | **Brook: waves** | Ford: stepping stones |
| Hall: gabled hall | Field: furrows | **Marsh: rushes** | Dale: two hills |
| Ridge: zigzag | Vale: river in a V | **Holt: holly leaf** | Croft: cottage |
| **Hurst: tree on a mound** | **Mead: bee** | Pond: duck | Stone: standing stone |
| **Well: pail** | **Grove: three trees** | **Atwood: two pines** | **Oakes: acorn** |
| Underwood: fern | Rivers: fish | Meadows: daisy | Bramble: blackberry |
| Winter: bare tree | **Frost: snow crystal** | **Day: sun** | Short: short sword |
| Swift: the bird | **Strong: tower** | Young: sprig | **White: white rose** |
| Brown: bear | **Green: leaf** | Stout: bull's head | Sharp: thorn |

*(Short's sword is a charge on a shield; there is no combat in this game and it means none. A knife would do if he would rather.)*

## 6. Where it shows

| Place | What | |
|---|---|---|
| **The house on the map** | a small painted shield standing by the door | §7 |
| The house's card | the shield beside the family's name in the heading | click the house |
| A person's page and card | the shield by their name; *"born a Grove"* with the Groves' on the page (§3) | |
| The chronicle, *People* | the shield by each family's heading; faint when nobody of the name is left | picture 4 |
| The family tree | on the line's banner and on every ribbon, in the place of the plain left tail | picture 4 |
| A grave | not on the stone, which is too small on the map; clicking the stone opens the person's page, which has it | |

Left out: the People list (names only, already tight), the villagers' clothes, and the village log.

## 7. On the house

**The map looks straight down, so nobody can see the face of a door.** *"On the door"* has to be something beside it. Three ways were
drawn on his own street, at his two usual distances (picture 2):

| | Good | Bad |
|---|---|---|
| **By the door** *(recommended)* | reads as painted by the family's own door; covers nothing; about a third of the house's width | a tree or a villager in front hides it for a moment |
| On a pole by the door | the easiest to spot | 36 flagpoles is a tournament, not a village; a door facing up the map puts the pole over the house |
| On the roof | never hidden by a person | a roof was never painted so; it sits on the slates he chose, and near the chimney |

**By the door:** 0.46 of a tile wide, upright on the screen whichever way the house faces, to one side of the step, with the
map's own shadow. Never smaller than 15 screen pixels, as the bronze plaque's glint has a least size. On his full screen the farthest zoom
is about 27 pixels a tile, where it is 15 and can be read; a small window goes out to 13 pixels a tile, where a house is about 20 by 10. There
the least size is the same and the shield nearly covers its step, so it can still be read but crowds. **Step 2 looks at that and hides it
below a size if it is ugly.**

- It is drawn with the house, under the trees and the people, as the step is. Some of the homes among his trees show half a shield.
- A house being built has none until somebody lives there. Every kind of home has one.
- It dims at night with the house.
- **The sick house uses the same doorway** (A321): herbs hung 0.34 of a tile to one side of the step and a straw bed in front of it. The shield
  goes on the other side, as it was drawn in the pictures. The straw is 0.95 of a tile wide and would lie over the shield's foot, so the shield
  is drawn after the straw or stands a little further along; step 3 looks at a sick house.
- No switch for it in the *Show* row. If he finds the streets busy, that is the first thing to add.

## 8. Saved state, old saves, determinism

- **Nothing is saved and nothing is hashed.** The shield is read from the surname, which is saved already. An old save has its shields the
  moment it opens.
- `family_sigils` is read by the view and checked at load. No sim rule reads it.
- **Call 4 is a sim change, and the only one.** It changes the surnames newcomers are given, and the state hash takes in surnames in one place
  only: a band still on the road (`StateHash.cs:1518`; a household's own is not in it). The first name tried is the same, so a
  run changes only where a name would have come back. Any golden that moves is proved by putting the old rule back and getting the old
  number. A band already on its way in a save keeps the names it has. The names a valley has ever had are kept in a set as people arrive,
  never gathered again from everybody who ever lived.

## 9. What it costs to draw

- One texture holds all the shields, made once when the game opens from the rows. A house's shield is one picture from it, laid into the
  house's kept drawing beside the step.
- `RoofSignature` gains the surname. A house is laid again when its family changes, and at no other time. Today the signature does not know
  the family, so without this a house taken over would keep the last family's shield.
- The least size makes the piece depend on the zoom in a small window, and the kept drawing is in tiles. So it is laid again at each zoom step
  only while the least size applies, which on his full screen is the farthest step or two. If that shows, the shields go in one run of
  their own.
- The bar is D1313's: 90 seconds on a copy of his Year 74 at 10×, before and after, on a quiet machine. No measurable change is the pass.

## 10. Who makes what

**Systems (this slice):** the rows and their checks, the shield's outline and partings drawn from the colours, placeholder pictures, the
texture, the house's piece, the five places on the pages, call 4's name rule, the tests and the probe's line.

**Art (a session of its own, later):** it can be done a few at a time, and each file replaces the placeholder of the same name.

| Piece | How many | Size |
|---|---:|---|
| The pictures, cream with the ink line, clear ground, readable at 15 pixels wide | 60 | 320×384 masters |
| The shield's frame and its slight shade | 1 | 320×384 |
| How the five partings' lines are inked | 5 | 320×384 |
| A faint version | 0 | a tint, as the empty house is |

## 11. Steps and tests for stage 2

1. **The rows.** Every surname in the shipped list has one; no two fields alike; no two names alike; a bad row refused by name; a surname with
   no row gets its letter.
2. **The name rule** (call 4). Tests first: a died-out name is not given while a fresh one is left; it is once they run out; an unpaired
   letter-kin's name counts; the goldens.
3. **The house.** The probe asks that every lived-in house in its village has its family's shield laid and that it changes when the family
   does. Then a window on a copy of his Elderwood, near and far, summer and night.
4. **The pages.** The same, by window.
5. The frame rate, before and after (§9). `names-and-birthdays.md` and `family-tree-art.md` move in the same commit as what they describe.

## 12. Joe's calls

| | The call | Recommended |
|---|---|---|
| 1 | The picture says the name, the same in every valley; or each valley deals them out | says the name |
| 2 | A couple's house shows the one family's shield; or both, halved | the one |
| 3 | On the map: by the door, on a pole, or on the roof | by the door |
| 4 | When a family dies out, its faint shield stays until a couple moves in, and newcomers are not given a name this valley has already had | yes to both |

Defaults that stand unless he says otherwise: newcomers bring their own; gravestones have none; *"born a Grove"* on a person's page; no
switch to hide them.

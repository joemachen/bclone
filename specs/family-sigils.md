# Spec: Family sigils

> Status: **✅ BUILT, in the windows only (D1318), and merged into `main` and pushed (`4bbf896a`, D1319–D1320); played. The solid faded shield
> of §6 is in too (`42d66788`, D1321–D1322). The frame, the
> five partings and all 60 pictures are painted (A533, A534) and merged (`db6356c1`, A535), not yet pushed (§10).** He first took all four recommendations to try (2026-12-19). Then, the same day and before the map's part was built: *"oh,
> let's pause. sigils on the map are too much visual clutter. let's keep it to a flavour accent in menus/windows only."* So nothing is
> drawn on the houses, there is no Settings tick, and nobody's clothes change.
>
> Joe, 2026-12-17: *"Flags/sigils for households/family lines"* (`DESIGN.md` §4, item 9(b), D1270); 2026-12-19: *"start family sigils
> in a new session"*.
>
> Neighbours: `names-and-birthdays.md` (whose surname a couple carries, D467), `family-tree-art.md` (the ribbons and the line's
> banner), `chronicle.md` (the People page), `nomads.md` and `library-borrowing.md §5.3` (newcomers' surnames).

---

## 1. What it is

One painted shield a family, beside the family's name in the windows: the family tree, the chronicle, a person's page and the cards.

It is a mark. It gives nothing, costs nothing, needs no building and unlocks nothing (`DESIGN.md` §1.1).

**There was already a family mark, and this grew out of it.** The surname was hashed into one of eight colours for the ribbons' tails and
the line's banner; in his Elderwood (Year 74) 10 of the 18 living families shared a colour with another. The sigil replaced that colour;
it does not sit beside it as a second, different one (§5).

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

**Who they were born to is not lost.** `Villager.ParentIds` are kept, so on a person's page the line of their birth (*"Born in Summer,
Year 38, to Fernridge and Pengard Strong"*) has the Strongs' small shield before it when they are a Strong no longer, read from the parents' surname (`SimWorld.BornTo`). Nothing new is stored. Both parents carried one surname at the birth;
if a widowed one later took another, the one who died first still carries it.

*Considered: the two families halved on one shield.* It was really done. It is twice the drawing, every house becomes its own one-off,
and it is a second rule to learn beside the name on the card. Joe took the one shield (call 2).

*Considered: a small difference for each younger branch.* Left out. It cannot be read at the size a window draws it.

## 4. The cases

1. **Newcomers.** A band's families and kin who come by letter already arrive with surnames of their own, so they bring their own sigils.
   A relative by letter wears their own on their card and their page; the house they live in keeps its family's. If they pair and are the
   older, the new home is theirs.
2. **A household dies out or leaves.** The empty house's card keeps the name and the shield, faded, until a couple moves in and the house
   takes their name (`BecomeTheFamilyOf`).
3. **The last of a line dies.** Nothing is removed. The shield stays in the chronicle and the family tree with their names.
4. **A name comes back with strangers.** Newcomers used to be given any name no *living* household carried, so
   a died-out family's name could arrive with a cart of strangers, and the chronicle and the tree showed them as one family.
   ✅ **Now** (`SurnameNobodyCarries`, Joe's call 4, D1318): a name nobody in this valley has ever carried, while there is one; then one whose
   family is gone; a living one only when every name is living. The re-founding already did this (`RefoundSurnameFor`). There are 60 names and no valley has used more than 25. It also covers
   an unpaired letter-kin living under another family's roof, whose name the old rule missed, and it always finds the last free name, which
   the old rule's four tries could miss.
   - In a save where a name has already come back, both families share the one shield. Nothing is renamed.
5. **The whole village dies and is re-founded.** The founders' names are new already, and so are their shields. The old families keep
   theirs in the chronicle.

## 5. What the shield looks like, and how a family gets it

**The picture says the name** (call 1). The Coopers have a barrel, the Carters a wheel, the Brooks waves, the Frosts a snow
crystal. Medieval families did this whenever their name allowed it (*canting arms*). Two things follow:

- **You can learn them without being told**, which is the point of a mark you see a hundred times a year.
- **Two families can never be alike**, because two families never have the same surname, and nothing is stored.

It also means the Coopers have the same barrel in every valley. *The other way, not taken:* each valley deals its families a shield from a pool by a hash of the seed and the surname, walking on to the next
free one when two would match. Every valley is then different, the picture says nothing about the name, and the order families arrived in
decides who walks on, so either it is saved or the tie is broken from the chronicle each time.

**A shield is a row** (`family_sigils` in `data/sim.config.json`, beside `household_names`): the surname, the picture, the field's colour,
a second colour, and how the two are parted: `Plain`, `Halved` upright, `Slanted`, a `Band` on top, a `Foot`, or a `Border`. The colours are
`sigil_colours`, an id and a paint each.

- **No two rows may have the same field, second colour and parting.** With ten colours and five ways to part them there are 235 different
  fields (not counting the two colours swapped) for 60 names, so two shields differ even where the picture is too small to make out. The loader refuses two rows alike, two
  rows for one name, a row with no picture and a colour that does not exist; a test asks that every shipped picture is in the folder.
- **The colours:** the tree's eight line colours as they were, with a near-black `#3a322c` and a gold `#b98322`.
  Pictures in cream `#f3e4bf` with the tree's ink line `#1e140c`: the woodcut look of `family-tree-art.md`.
- **A modder's surname with no row** gets a plain shield, its colour hashed from the name as before. A modder's own
  row is a name, a picture and colours. A new picture is a PNG in `textures/sigils/`, 160 × 192 or any size of that shape.
- **The field's colour becomes the family's colour** on the ribbons and the banner in place of the hashed one. Some families' ribbons
  changed colour; the Greens' purple becomes green.

The 60 pictures, all painted (A533, A534).

| | | | |
|---|---|---|---|
| Thatcher: sheaf | Cooper: barrel | Mason: square and dividers | Weaver: shuttle |
| Chandler: candle | Fletcher: arrow | Smith: anvil | Miller: mill sails |
| Carpenter: axe | Wright: mallet | Tanner: hide | Fuller: folded cloth |
| Forester: horn | Baker: loaf | Brewer: tankard | Hayward: fork and rake |
| Pinder: gate | Sawyer: saw | Wainwright: cart | Potter: jug |
| Carter: wheel | Skinner: rabbit | Draper: shears | Clark: quill |
| Hill: hill | Wood: log | Brook: waves | Ford: stepping stones |
| Hall: gabled hall | Field: furrows | Marsh: rushes | Dale: two hills |
| Ridge: zigzag | Vale: river in a V | Holt: holly leaf | Croft: cottage |
| Hurst: tree on a mound | Mead: bee | Pond: duck | Stone: standing stone |
| Well: pail | Grove: three trees | Atwood: two pines | Oakes: acorn |
| Underwood: fern | Rivers: fish | Meadows: daisy | Bramble: blackberry |
| Winter: bare tree | Frost: snow crystal | Day: sun | Short: short sword |
| Swift: the bird | Strong: tower | Young: sprig | White: white rose |
| Brown: bear | Green: leaf | Stout: bull's head | Sharp: thorn |

*(Short's sword is a charge on a shield; there is no combat in this game and it means none. A knife would do if he would rather.)*

## 6. Where it shows

| Place | What |
|---|---|
| The family tree, *The village tree* and a person's own | on the line's banner, and over the left tail of every ribbon; faded with the gone |
| The chronicle, *People* | by each family's heading; faded when nobody of the name is left |
| A person's page | by their name; the family they were born to has its small shield before the line of their birth, when a wedding gave them another's (§3) |
| A person's card | by the line that names their household. ⚠️ Not at the head: the longest name has no room beside it (the probe said so) |
| A household's card | at the head; faded on a house nobody is left in |

**A faded shield is solid** (D1321): its colours go 45% of the way to the dead ribbons' `#b4aa98` and every pixel stays as solid as it was.
It was see-through first, and the ribbon's edge and tail showed through it (Joe: *"it looks weird to see both layers"*).

## 7. Not on the map

⛔ **Nothing of it is drawn on the map**, at Joe's word (2026-12-19): *"sigils on the map are too much visual clutter. let's keep it to a
flavour accent in menus/windows only."* A shield by every door, on a pole and on the roof were drawn on his own street for him (D1317);
none was built. The same goes for the family's colour on cloaks, which was his own *"maybe"* of that morning: a cloak's dye is still the
household's, in founding order (`villager-art.md §9`).

## 8. Saved state, old saves, determinism

- **Nothing is saved and nothing is hashed.** The shield is read from the surname, which is saved already. An old save has its shields the
  moment it opens.
- `family_sigils` and `sigil_colours` are read by the view and checked at load. No sim rule reads them.
- **Call 4 is a sim change, and the only one.** It changes the surnames newcomers are given, and the state hash takes in surnames in one place
  only: a band still on the road (`StateHash.cs:1518`; a household's own is not in it). The first name tried is the same as before, so a
  run changes only where a name would have come back. A band already on its way in a save keeps the names it has. The names the valley has had
  are read when somebody comes, which is a few times a generation; nothing is kept for it.

## 9. What it costs to draw

A shield is made the first time a window asks for it and kept (`FamilyShields`): the painted field and parting in the row's colours, the
painted frame, the picture over them, with mipmaps. Nothing is drawn while the windows are shut.

## 10. Who makes what

**Systems (this slice):** the rows and their checks, the shield's outline and partings drawn from the colours *(painted files since A533)*, placeholder pictures, the
five places in the windows, call 4's name rule, the tests (`FamilySigilTests`) and the probe's `family shields:` line.

**Art:** it can be done a few at a time, and each file replaces the placeholder of the same name. ✅ **All painted
and merged (A535): the shield and eight for his eye (A533), the other 52 at his *"Yes, paint them"* (A534).**

| Piece | How many | Size |
|---|---:|---|
| The pictures, cream with the ink line, clear ground, readable at 20 pixels wide | 60 | 320×384 masters |
| The shield's frame and its slight shade | 1 | 320×384 |
| How the five partings' lines are inked | 5 | 320×384 |
| A faint version | 0 | made from the painted one (§6) |

**How they are painted (A533).** The family tree's woodcut (`family-tree-art.md`): the ink line cut a little unevenly and heavier on the
side away from the light (upper left), flat cream, the shade cut in with tapered strokes. A second, darker cream `#e3cb98` may mark a
second stuff (the acorn's cup, the bear's fur, the sprig's earth). The fine cuts are kept thin and the shapes stout, or at 20 pixels they
average to grey. Each is looked at 20 wide, beside the placeholder it replaces. Two more rules (A534): a picture stays clear of the frame,
and it leaves the row's second colour showing, since that colour may be what tells two families apart *(the probe's `family shields:`
asks for it)*.

**The files, in `textures/sigils/`, all 160 × 192** — nearly three times the largest a window draws on his screen (38.4 high × 1.71 = 66 pixels), and enough for a 4K screen at the largest text (about 173). The masters, 320 × 384, and the scripts that paint them are in
`D:\Projects\brushes\sigils\` (`cut.py` the tool, `pictures.py`, `trades.py`, `land.py` and `wild.py` a function a picture, `shield.py` the
shield, `place.py` how large a picture stands clear of the frame, `fits.py` whether it does, `build.py` writes both sizes).

| File | What |
|---|---|
| `<picture>.png` | a name's picture, cream and ink on clear ground |
| `shield/field.png` | the whole shield's ground, in greys: the game colours it, **white the row's colour, black the ink** |
| `shield/halved.png`, `slanted.png`, `band.png`, `foot.png`, `border.png` | where the second colour lies, with the inked line between, in the same greys |
| `shield/frame.png` | the outline, the shade from the lower right and the thin light along the upper left, in its own colours |

The game lays them in that order: field, parting, frame, picture. A modder may replace any of them.

## 11. Steps

1. ✅ The rows and their checks. 2. ✅ The name rule. 3. ⛔ The house: not built (§7). 4. ✅ The windows. 5. ✅ Painted pictures (§10), all 60 (A533–A535).

## 12. Joe's calls

| | The call | His answer, 2026-12-19 |
|---|---|---|
| 1 | The picture says the name, the same in every valley; or each valley deals them out | says the name |
| 2 | A couple's house shows the one family's shield; or both, halved | the one |
| 3 | On the map: by the door, on a pole, or on the roof | by the door, to try; then **not on the map at all** (§7) |
| 4 | Newcomers are not given a name this valley has already had | yes |

The birth family's shield on a person's page and newcomers bringing their own are defaults he was told of and let stand.

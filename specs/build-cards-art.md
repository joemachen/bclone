# Spec: The build cards' paintings — one small painting per building (art lane)

> **Now (A433, 2026-12-08): every card on the bar painted — 40 of 40 by the probe — the roads' two (R1) built on `art`, §5;
> ⭐ merged into `main` at his *"Merge"* (A434, `92b359b2`), ⬆️ pushed at his *"Push main"* (A435).** *(The status below is A341's.)*
>
> **Status: 🎨 ALL 37 PAINTED on `art` (A341, 2026-11-28), unmerged; claimed A340 (Joe: *"start painting cards for every building"*). ✅ Wired into the build bar since, by the systems lane — `specs/build-cards.md`, built on `slice/build-cards` (D970–D973), merged into `main` at his *"approved. merge."* (D974, `ca703d1f`) and pushed at his *"Push main"* (D975).** *(Read "Nothing wired." until A489.)* ✅ **Joe: *"Looks good"* (A342)** on the sheet `D:\Projects\brushes\build-cards\all_cards.jpg`. 🔀 **Merged into `main` at his word (A343, *"Merge"*, `ac478f0a`) and pushed (A344).**
> - **Joe's picks (the mock):** version **A** (*"A, docked beside"*), and the five Food paintings and their sentences
>   approved as drafted (*"the paintings and sentences are fine as drafted"*).
> - **Paintings:** 37: Food's five from the mock, and 32 more (A341).
> - **Mock:** `D:\Projects\brushes\build-cards\build_cards_pick.jpg`.
> - **Brief:** the coordinator's, `D:\Projects\brushes\build-cards\brief.md`.
> - **Neighbours:** `build-bar.md`, `hud.md §8` (the flyout is its own floater) and `ui-assets.md §4.2` (each building's icon
>   motif, which a painting grows up from).

---

## 1. What a card is (A, as Joe picked it)

- **The Card:** each building on a category's flyout is a small card, its **name on top** (never a picture alone, `build-bar.md
  §2`), its painting below.
  - The card is **72 × 108 logical**: the name band 17, the painting **66 × 84**.
  - The open flyout stands about **13 %** of the screen's height (136 px of Joe's 1080; today's flyout is 111 px). The bar does
    not change, and `bar height` stays 110.
- **The info card** shows on hover over a card, and **stays while that building is in hand**. It is text only (A), docked
  beside the flyout, its foot on the bar's top. It holds:
  - the name and icon;
  - **the cost**, from the row's `Materials`;
  - **the rules** — hard ones from `MustTouch`, `MustBeNear`, `HuntingRadius` and `Singleton`; soft ones worded as facts with a
    number, from a reach the config holds;
  - **one sentence**, written by hand (no field holds it today).
- **While held**, each hard rule checks itself against the tile under the cursor. A rule the spot breaks turns rubric red and
  gives the sim's own refusal sentence.
- **The owed medallion** is drawn by the game over the card. It is not a second file.
- **Fallback:** a building with no painting shows its icon on a plain wash, so a modder's building is never blank.

## 2. The paintings (this lane's part)

- **What each painting is:** the icon grown up — the building in **elevation**, **one telling prop**, a little ground and a sky
  wash. **No people:** at the smallest real case (a 1280-wide window, UI 75 %) a painting is about 37 px wide, and figures
  turn to mud.
- **The look:**
  - the icons' woodcut (A103): the near-black pen, flat world colour, the shade side hatched;
  - over brushgen watercolour washes for the sky and the land;
  - each building's main fill is its world colour, as its icon's is.
- **Files:** `src/Kith.Game/textures/ui/cards/<name>.png`, **264 × 336** (4 × the painting's logical size), RGB, opaque,
  sRGB, with its `.import`.
  - Named after the row's name in the data, as the icons are (A111): lower case, apostrophes dropped, words hyphened. A
    modder's building is drawn by adding `<its name>.png`.
- **Masters:** the PSDs and the script stay outside git, as the icons' do (`D:\Projects\brushes\build-cards\cards.jsx`; PSDs
  in `paint/psd/`).
- **Version B's wide painting is not made:** Joe picked A.

## 3. The list — every building the bar offers (37)

| Category | Buildings |
|---|---|
| Works | builder's hut, smithy, workshop, wooden bridge, stone bridge |
| Food | forager's hut ✅, farmhouse ✅, fishing hut ✅, hunter's lodge ✅, brewery ✅, mill, bakery, barn |
| Resources | forester's hut, woodcutter's hut, quarry, iron mine, tailor's shop |
| Storage & trade | stockpile, granary, warehouse, market, market stall, trading post |
| Knowledge | library, great library, school |
| Civic | town hall, tavern, small cemetery, cemetery, large cemetery, herbalist's hut (W6 piece 2's row, ahead of its merge) |
| Homes | house, stone cottage, insulated manor, well |

✅ = painted in the mock and approved as drafted. All 37 are painted (A341).

### 3.1 Painted (A341)

- **The files:** `textures/ui/cards/<name>.png`, 37 of them, each 264 × 336, RGB.
  - Flattened onto the paper colour `#e9d6ae`: the export's downsize left some edge pixels at alpha 230, and a card is opaque.
  - Each has its `.import`, lossless with mipmaps, as the icons have (`mipmaps/generate=true` set by hand; the project's default is off).
- **One scene each.** Each scene's backdrop suits the building:
  - meadow, village, woods or rock;
  - a river for the bridges and the trading post;
  - a raised wash for the quarry and the mine.
- **The three cemeteries** differ by their bounds, so they tell apart at 37 px:
  - the small one: a picket fence, two stones and a cross;
  - the cemetery: a hedge and a lych gate;
  - the large one: a stone wall, the lych gate, a yew and ten stones.
- **Checked at 37 px** on the sheet's lower strip. Two were repainted once after that check:
  - the small cemetery, whose stones were specks;
  - the herbalist's lavender, which read as eggs.
- **Scripts:** `D:\Projects\brushes\build-cards\cards.jsx` (the scenes) and `sheet_all.py` (the sheet).

## 4. For the systems lane (when the bar is built — not this lane's)

- **A `description` field on each building row.** The five Food sentences Joe approved are drafts for it:
  - *forager's hut:* "Foragers walk the land around it for berries, roots and greens, and carry them home to the stores."
  - *farmhouse:* "The farmer sows the fields you paint beside it in spring, and reaps them in autumn."
  - *fishing hut:* "Fishers work the water off its jetty, and the catch changes with the water and the season."
  - *hunter's lodge:* "Hunters bring home meat and hides from the woods around it; game hunted hard grows scarce, and comes
    back when left alone."
  - *brewery:* "The brewer turns barley into ale, for the tavern to pour."
- **The bar's code:**
  - the cards in the flyout, reading `textures/ui/cards/<name>.png`, with the icon-on-a-wash fallback;
  - the docked info card;
  - the held rule check against the cursor's tile (`CanBuildAt`'s refusal is already the sentence it shows).
- **A probe line**, when the cards are wired: every bar building has its card or falls back; each file is 264 × 336 and
  imports. It comes with the wiring, as the icons' did (A102).

## 5. The roads' cards — ✅ R1 BUILT ON `art` (A433, 2026-12-08, Joe: *"Yes, all four"*); MOCKED THREE WAYS AT A432

- **Built:** R1's two paintings, `gravel-road.png` and `cobbled-road.png` in `textures/ui/cards/` (264 × 336, RGB as the 37, their
  `.import` with mipmaps on). The probe's `build cards:` line reads 40 cards, 40 painted, none on the wash (38 and 2 before).
  ⭐ Merged into `main` at his *"Merge"* (A434).

- **What was missing:** W9 put the gravel road and the cobbled road on the bar under Works (D1025, D1097), after the 37 were
  painted (A341), so their cards show the fallback — the icon on plain paper — beside five painted Works cards. Found by the
  art lane's open list (A427's notes), asked for by Joe through the coordinator.
- **Made as the 37 were:** the same Photoshop-by-script pipeline and the icons' woodcut over brushgen washes — a scratch copy of
  `cards.jsx` with six new scenes (`D:\Projects\brushes\road-cards\roads.jsx`, `paint.ps1`; PSDs in `paint\psd\`). Shown in the
  game on a copy of his Ashbourne (`ashbourne-larch-heath-28`, autosave of 2026-12-08), each way's two paintings dropped into a
  scratch copy of `art` and the Works flyout captured (`render.gd`, `ways.sh`, `compose.py`).
- **Sheet:** `D:\Projects\brushes\road-cards\road_cards.jpg` — the flyout today and with each way; the six paintings at full
  size; each at the smallest real size (37 px) beside the stone bridge and the workshop.

| Way | What it shows | For | Against |
|---|---|---|---|
| **R1 — the road away** ⭐ | the icon grown up: the road running from the card's foot to the hills in perspective, verges and a few trees; a heap of grit with a shovel (gravel), a stack of setts with a rammer (cobbled) | reads as *road* at 37 px, as the icon does; a scene with sky like the other 37 | the two differ by their surface and prop only — but that is what differs in the game |
| R2 — the lane across | the road passing a cottage, seen low, the same props in front | most *village* | at 37 px the cottage leads, and it reads as a house card |
| R3 — from above | the road as the map paints it: pale grit or grey setts, inked each side, across the grass | ties the card to the map's look | the only card of 39 with no sky and no elevation; at a glance the cobbles read as a brick wall |

- **The call, his:** which way, R1 recommended. Nothing outside the lane's table: two PNGs in `textures/ui/cards/` with their
  `.import` (mipmaps on, as the 37), named after the rows (`gravel-road.png`, `cobbled-road.png`). The card code already reads them;
  the probe's `build cards:` line counts two fewer *on the wash*.

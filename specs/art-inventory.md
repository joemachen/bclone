# Inventory: every piece of art the game still needs

> **Status: ⭐⭐ §17 is the standing *awaiting paint* register under Joe's rule (A561), from the audit of 2026-12-21 (A563), every row read against the code again and put in batches at A619 (2026-12-24); 105 left since A631 — read it first. Before that: an audit, read off `main` at 880db1e (2026-10-30, D653); B1 resolved (D654); ⭐ brought up to date at A442 (2026-12-10, read off `main` at `5d485809`): §0's answer rewritten, §16 every piece painted since A222, §17 what is still drawn in code with the watercolour on — the tables in §2–§12 keep their D653 reading with the rows later entries annotated.** Joe: *"Build an art asset inventory for Kith so I
> know everything that still needs real art."* Not a spec and not a plan — it invents nothing and decides nothing, and
> **it does not reopen the art.** ~~Everything here stays under HANDOFF's **🅿️ ART: PARKED** (D639) until Joe reopens it.~~ **Reopened in part (D699, 2026-11-06): a second lane, in its own worktree and systems first, works the view-only rows in files the systems lane does not open — the terrain shader in the lab (§3), the theme and font (§11), the app icon and splash (§12). The building, glyph, goods, tree and world-draw rows (§4–§10) wait for house tiers. The lane rule and the no-go table are HANDOFF's 🅿️ section.**
> Companion to `content-inventory.md` (what the village *has*); this is what the village *looks like* and what stands in.
> ⚠️ **Dated the day it was read.** A building, good or animal added after D653 is not in these tables.
>
> ⭐ **The art lane's order (Joe, 2026-11-15, A90): *"i want to work on villagers for the next art piece. And then the UI"*** —
> the villagers (`villager-art.md`, specced and mocked A90), then the parchment-and-wood interface (§11). **And a running list
> (his: *"take note of the systems work being done and all of the buildings and art pieces that will have to be created for
> that"*) — §15, kept current from each systems spec's art section (D774's rule).**
>
> **Key:** ✅ finished / approved · 🟨 placeholder, drawn in code · ⬜ not drawn at all · 💭 planned, nothing in the sim yet.
> **Blocked by** names a call in §1 (B1…B14).

## 0. The one-paragraph answer

**⭐ As of A442 (2026-12-10): with the watercolour on, nearly everything the player looks at is painted.** The ground is watercolour from painted textures with the land's height drawn on it; the trees, crops, deposits, paths, roads, bridges and river are painted; every finished building is its roof seen from above with a yard of its own things; the villagers, the animals and the carter are drawn in pen and wash and move; the night, the snow, the seasons and the fades are in; the title, the seal, the cards, the icons and the UI's chrome are painted (`ui-art.md`, `ui-assets.md`). ~~**What is still drawn in code is §17** — a short list, most of it the watercolour-off stand-ins kept on purpose.~~ **⭐ Not short (A563): the audit of 2026-12-21 found 152 things still drawn — 124 to paint, 28 tools that stay; §17 is now the standing *awaiting paint* register under Joe's rule (A561), and every row stays until its painting is in.** **§16** is what was painted after A222, with its entries. The paragraph below is the answer as it stood at D653, kept so the distance travelled reads.

*As read at D653 (2026-10-30), no longer true:* **There is no art in the game.** Every world thing and every icon is a flat-colour polygon, disc or line drawn in code on
parchment with an ink edge; the ground is one CPU-baked texture of flat colours with value noise
(`ValleyTexture.cs`). The image files in the repo are the grass masks and season atlas (`textures/grass/`), used only by
the separate Grass Lab scene, and the reference JPGs under `art/`. **The one approved look is the grass**
(`looks/grass_approved.tres`, D632–D633), and it is not in the valley yet. The world *palette* is approved for
legibility (D637–D639) — approved as colour, not as art. The UI is Godot's default theme and built-in font, and the app
icon is the stock Godot logo.

## 1. The calls that block the style

> ⭐ **The concept sheets are a STYLE source only, not a projection (A80, 2026-11-14; Joe: *"Style only, top-down"*).** Thirty
> images in `art/concept art/` (committed on `art` at his *"yes"*, A81): twelve numbered sheets (visual target, shape
> language, building design sheet, tier progression, material studies, vegetation and terrain kit, seasonal colour script, path
> and road tiers, villager lineup, props, UI style frame, readability test) and eighteen single buildings. Every building in them
> is drawn at an angle; **A31 stands — the valley, its trees and its buildings are drawn straight down.** What is taken from them:
> the timber framing and the roof and wall colours (sheet 03's palette: *terra umbra*, *tectum rubrum*, *lignum quercus*,
> *ferrum veteris*, *paries dealbatus*), the ink line, and later the parchment. Sheet 08 (meadow, trampled trail, worn footpath,
> rutted cart track, cobbled road) **bears on the path look (Joe: *"yes"*, A81)** — set beside the A/B/C mocks and the painted
> paths he picked (B, A72–A74), perhaps as a progression the wear grades step through; the pick is his, with the art lane.

These are what decide *what kind* of art each row needs. Most rows below cannot be drawn finally until B1–B4 are answered.

| # | The call | Where it stands | What it blocks |
|---|---|---|---|
| **B1** | ✅ **RESOLVED (D654): the game ships image assets** — textures, sprites, icons, backdrops. B1 no longer blocks any row below. *As found:* **Is the game allowed image assets at all?** The view cited *"the project ships no image assets (D26)"* in five places (`GoodsPalette.cs:22`, `TradeGlyph.cs:10`, `BuildingGlyph.cs:11`, `ToolGlyph.cs:56`, `MomentGlyph.cs:10`) and `build-bar.md:37` calls it *"⛔ D26 — no image assets"*. ⚠️ **But D26 in `DESIGN.md §7` is "the world has bounds and the map has a camera"** — it says nothing about images. The rule was real in the code and had no decision behind it in the log; D654 voids it and every citation now points there. | ✅ Joe, D654 | Nothing now. It blocked every sprite, texture, icon, portrait and logo below. |
| **B2** | **D68's destination — *Foundation* (painted 3D) or a 2D drawn map** (`world-legibility.md §7` call 5; D68 at `DESIGN.md` §7). Parchment and the `art/` references point at 2D drawn. **✅ ANSWERED (D725, 2026-11-11), Joe: *"2d map only."* — a 2D drawn map.** | ✅ 2D drawn map (D725) | Everything in the world: projection, buildings, villagers, animals. |
| **B3** | **Phases 7–8: a 3D front end (`src/Kith.Game3D`) on top of the same sim**, the 2D view kept as the debug/probe view (`DESIGN.md §4`, "Phases 7 and 8"). If it stands, finished 2D world art is the debug view's. **⛔ WITHDRAWN (D725): there is no 3D front end; the 2D map is the game, and its art is the shipped art.** | ✅ Withdrawn (D725) | Whether 2D world art is the shipped look or a stopgap. Tied to B2. |
| **B4** | **Projection and turning.** The view is flat top-down (D27) and footprints turn freely — homes to any 1/64 turn (D411), any building since gridless, one piece at any angle (D650). The `art/` references are **fixed-orientation ¾ sprites** (origin 0.5, 1.0; `art/art-direction-hand-drawn-orthographic-asset-pipeline.jpg`). Nothing reconciles the two. Store crates already snap to a quarter turn (D423), which is a precedent. **✅ ANSWERED (A31, 2026-11-10), Joe: *"we shouldnt draw at an angle. buildings must rotate."* — every sprite is drawn straight down; `art/`'s ¾ sheet is the style, not the projection.** ⚠️ Still open: a turned sprite turns its painted light with it — buildings painted unlit and lit by the game, or the light turned; the trees dodge it by mirroring along the light's diagonal (`tree-sprites.md §3`). | ✅ Straight down (A31); the light, open | Every building, villager, animal and object sprite. A ¾ sprite cannot turn to 1/64. |
| **B5** | **The tree look** — ink-outlined canopies over an in-band green, or mid-tone washes without lines (`world-legibility.md §7` call 4). Canopies sit in the ground's band as an interim (D637). **A28: ink-outlined crowns, the ground not outlined (Joe); A29: painted tree sprites specced, `specs/tree-sprites.md`; A30–A31: Joe's four calls answered — straight down (crowns seen from above, mirrored along the light, never turned), one leafy kind, he paints the atlas, 1–2 trees a tile.** | ⏸️ waiting on Joe's atlas, `tree_sprites.png` (`tree-sprites.md §3`); the four calls answered (A30–A31) | Canopies, saplings, the woods ground, berries and game drawn in the woods. |
| **B6** | **The terrain shader's open questions** (`terrain-shader.md §2–4`, *specced A1, being built in the lab*): snow's blend (lerp or lighten — Multiply cannot reach a colour lighter than parchment), paper grain anchored to the land or the window, ground kinds as flat fills, washes or textures, splat blending and edge bleed. | 🅿️ Parked | All terrain rows; the grass going into the valley; snow. |
| **B7** | **UI chrome: slate or parchment.** D637 call 3 keeps the UI's own chrome slate (only pictures of world things sit on a parchment chip); the `art/` references show parchment panels and wax seals. **✍️ Reopened by the UI piece (A96, `specs/ui-art.md`): three looks mocked on his saves — A parchment leaves (recommended), B parchment in oak, C leather and gilt (dark kept).** | ✅ **Not slate (A97, Joe: *"confirmed i dont want the UI to stay slate"*): parchment scrolls in the manner of manuscripts, with watercolour of their own, rolled up to close** — `ui-art.md §8`; was slate (D637); ⭐ **the oak the only look since A628** (`alternate-ui.md`) | Panels, windows, buttons, theme, font. |
| **B8** | **Tiers, which are content not yet decided:** house tiers (cabin → cottage → manor; `DESIGN.md §5`, D206), barn tiers (lean-to → timber → stone; `TECH-EXAMPLE.md`), the mill as a watermill by water and a windmill elsewhere (`buildings-plan.md §4.3`). | 💭 No rows | Each tier needs its own art. |
| **B9** | **The condition look** — *"steps rather than cracks or smoke"* (`building-condition.md` line 101) was Claude's call; Joe approved what he saw (D560) but never chose against cracks. | ✅ Played | Whether damage art is a tint or drawn wear. |
| **B10** | **Which animals.** Kept: cattle only, one kind first (`livestock.md §0`). Wild: no species, *"no models is fine for now — but we're going to have to add models in eventually"* (`hunting.md §9`). Fish subtypes deferred (`fishing.md §10.1`). `TECH-EXAMPLE.md` names 25 species. | Open | The whole animal list. |
| **B11** | **Fire, blight and drought** must be *telegraphed, legible on the map, and answerable* (`DESIGN.md §4`, Phase 5) and have no spec, so no visual state is designed. | 💭 Phase 5 | Burning/burnt buildings, blighted fields, dry ground. |
| **B12** | **A villager has no picture, on purpose** (D431, `the-cards.md §2a`). | ✅ Decided | Villager portraits — none needed unless reopened. *(Reopened by Joe, 2026-12-20: mocked, waiting for his picks — A547, `villager-portraits.md`.)* ✅ **Replaced (A548): built at his *"Build as recommended"* — a painted portrait on the card, the page of their life and its tree; merged and pushed (`b7ff1eba`, A549).** |
| **B13** | **Clothing** ~~is specced and parked (D534, `clothing.md`); no look is specified.~~ ✅ **The coat is built (D659–D667) and invisible on the map; its look is a moss mantle in `villager-art.md` (A90)** — the wool coat (§15, item 8) wants a second. | ✍️ A90, ⏸️ Joe's pick | Villager variants by dress. |
| **B14** | **Goods seen arriving and leaving stores** — Joe, D418: *"visual goods being added to / removed from each building"*; the crates are the placeholder (`storage-and-distribution.md`, D419). | Wanted, art pass | Store stock art. |

## 2. Terrain

| Item | Stands in now | Variants needed | Blocked by | State |
|---|---|---|---|---|
| **Grass / open ground** | Flat parchment `#e6d6b0` with a ±3.5% bloom in the bake (`VillageMap.cs:71`; `ValleyTexture.cs:608`) | 4 seasons, blended (20 days held, 10 blending — `seasonal-grass.md §6.4`) | B6 — the shader to put it in the valley | ✅ **Look approved** (D632–D633, `looks/grass_approved.tres`, refs in `art/grass/`) — **lab only, not in the valley** |
| Water and shallows | `#6f97ad` shading to `#9cbccb` by edge confidence — the only shoreline (`VillageMap.cs:123`, `:135`) | Seasonal tint? River never freezes (`fishing.md §10.3`). **⭐ A47 approved; 🔨 A45 built, A46 at the game's speed (✍️ A44): drawn, not filled, with the tick on — echo lines, a darker channel, ripples drifting downstream while time runs (`river-drawn.md`)** | B6 | 🟨 |
| Woods ground / young wood | `#9aa47a` / `#b3b98d` with two-octave foliage noise (`ValleyTexture.cs`) | Seasons (no spec asks), far-view bake | B5, B6 | 🟨 interim (D637) |
| Stone seam / iron seam | `#b4ab99` / `#b9906f` with grain noise | Unworked / worked | B6 | 🟨 |
| Quarry and mine floor | Traced fills `#a39b8e` / `#bf957c` (`VillageMap.Meshes.cs:486`, `:495`) | Grows as worked | B6 | 🟨 |
| Ploughed / sown / ripe field | Traced fills `#b39874` / `#a8b07a` / `#d6b55c`, drawn per tile, not baked (`VillageMap.cs:208–219`) | See §4 (crops) | B6 | 🟨 ⭐ **A62 approved;** 🔨 **A61 built (✍️ A59, `painted-crops.md`)** — wheat's young, growing and ripe and the shared ploughed, stubble and snow, seamless, world-anchored, rows east–west; a folder a crop; for Joe's eyes |
| Valley edge and beyond | `#c4b48f` beyond, a 2px `#8c7a5c` edge (`VillageMap.cs:77`, `:4003`) | — | B6 | 🟨 |
| Optional grid | 1px `#d2c29c` lines (`VillageMap.cs:4016`) | — | — | 🟨 debug aid |
| **Snow** | ⬜ nothing — no season is drawn anywhere in the valley | Snow cover, melt | B6 (needs a non-Multiply blend) | 🟨 lab only: its own layer, Lerp / Screen / Lighten, behind a switch (A4); ⭐ approved at Joe's tuning (A9): Lerp, `#f8f6f1`, patchiness 0.03, patch 3 tiles, the amount the season's; the valley waits for house tiers 🔨 **A76: snowfalls you can see (`snowfall.md`) — three or four a year, flakes on their own see-through layer; the ground a frost then drifts read off the land; for Joe's eyes** 🔨 **A77, at his first look: the flakes fall into the valley (their shadows closing in) as six designs of ink-and-wash crystal and fine specks; the snow lies by the land's shape — the heights first, a painted edge pooled along the contours, the banks shedding it, the slopes' relief cool on it** |
| Watercolour textures for stone, clay, dirt, the rest | ⬜ — flat fills in the band | woods, stone, iron, water (young wood and shallows derived) | B6 | ✍️ specced, `ground-textures.md` (A12): full colour, one seamless 2048² tile a kind, woods first; nothing painted. Fields and quarry floors wait for `VillageMap`. ⚠️ *Clay has no terrain kind in the sim.* |
| Paving (dirt → gravel → cobble) | ⬜ | 3 grades | B6 | 💭 `DESIGN.md §2.6`, no sim. ⚠️ The cobbles are kept for this (A72): Joe's concept cobbles the village's lanes, and cobbling packed earth would claim stone nobody laid (`painted-paths.md §2`); A72's mock C is the first sketch of the cobble grade |
| Dry ground (drought) | ⬜ | — | B11 | 💭 |

## 3. Shader and tile support

| Item | Stands in now | Needs | Blocked by | State |
|---|---|---|---|---|
| **The valley's terrain shader** | ⬜ — the valley is a `DrawTextureRect` of the CPU bake (`VillageMap.cs:5224`) | One canvas_item shader with a coverage channel (D628 option A) | B6 | 🟨 `terrain-shader.md` specced (A1); all four pieces built in the lab (A2–A5); splat, bleed, grain and snow approved (A7–A9), the map a lab fake; the whole stack fits the GPU bar, 1 ms at 4K (A11); §4 says which piece stands |
| Grass shader | `grass_lab.gdshader` + season and anti-tile includes, masks v02–v06, `grass_seasons.png` (256×16) | Integrated into the valley | B6 | ✅ look / ⬜ in game |
| Paper grain | `paper_grain.gdshader`, procedural, **screen-anchored** placeholder, strength 0.15 a placeholder; the approved look's is 0.12 (A10) | World-anchored grain | B6 | 🟨 lab only; world-anchored built behind a switch (A3); ⭐ approved at 0.065 tiles, under the village (A9) |
| Splat blending between ground kinds | The bake's domain-warp and 3×3 kernel give smooth contours (`ValleyTexture.cs:468–588`); no blending | Blend + edge bleed | B6 | 🟨 lab only: splat and bleed behind switches (A5), the river's edge held hard; ⭐ approved by Joe at sharpness 5.5, reach 0.33, scale 0.30 (A6–A7); the valley waits for house tiers |
| Snow blend | ⬜ | lerp / lighten mode | B6 | 🟨 all three built in the lab (A4), ⭐ Lerp, approved (A9) |
| Debug readout backing | ⬜ — frame/draw lines are illegible on parchment (`Main.cs:8275`) | A dark backing | — | ⬜ 🅿️ parked list |

## 4. Trees and vegetation

| Item | Stands in now | Variants needed | Blocked by | State |
|---|---|---|---|---|
| **Mature tree** | 3–4 discs per forest tile, `#7d8c5c`, r 0.20, per-disc shade; only above ~24 px a tile, the bake below (`VillageMap.Meshes.cs:418–427`; `VillageMap.cs:4947`, `:5118`) | Seasons (leaf colour, bare winter) — `tree-sprites.md` piece 4; felled/stump. **🔨 A35: with the watercolour tick on, Joe's painted atlas (`textures/trees/tree_sprites.png`, 8 crowns from above), 1–2 a tile; A36: + 4 conifers, 4 birches, 4 willows chosen by place, over the whole village, at every zoom, a *draw the trees* tick; A41: through the year — an autumn set, a winter set (deciduous bare, conifers snowy), crossfaded over each turn** | B5, B4 | 🟨 interim (tick off) / 🔨 painted (tick on, piece 1) |
| Sapling | 2 smaller discs, `#98a56f`, r 0.13 (`Meshes.cs:420`); with the tick on (A35) 2 painted trees at 0.55 until the young atlas | Growth to mature; ~~`tree_sprites_young.png`~~ young cells in each season's atlas (piece 2) | B5 | 🟨 ⭐ **A52 approved;** 🔨 **A51 built (✍️ A50, `tree-sprites.md §10`): three painted saplings a young tile, each place's kind, through the year — for Joe's eyes** |
| Tree species | ⬜ — the sim has no species, only Forest and Sapling | — | B10-ish (content) | 💭 |
| Berry bush (forage) | 3 discs `#840c26` on 1 woodland tile in 16, toggleable (`Meshes.cs:362–382`) | Picked / regrowing, seasons | B5 | 🟨 |
| Wheat field — ploughed | Field fill + 3 furrow lines at 0.8× | — | B6 | 🟨 |
| Wheat field — sown | Sown fill + 5–7 short shoots | Growth through the season | B6 | 🟨 |
| Wheat field — ripe | Ripe fill + 10–12 stalks in the wheat goods colour (`VillageMap.cs:6423–6514`) | Reaped stubble, winter rot (`crops-and-orchards.md §5–5.1`) | B6 | 🟨 |
| A trail worn through a field | Extra trail mesh (`VillageMap.cs:6312`) | — | — | 🟨 |
| Other crops | ⬜ — wheat is the only crop; **barley's three stages and icon ✅ approved and in `textures/` (A162–A163, `painted-crops.md §9`), drawn once W7's crop merges** | 6 exotic crops in `TECH-EXAMPLE.md` | — | 💭 |
| Orchards | ⬜ | Growth, blossom, fruit | — | 💭 deferred (`crops-and-orchards.md §8`) |
| Blighted field | ⬜ | — | B11 | 💭 |

## 5. Buildings

> ⭐ **A86 (2026-11-15): with the watercolour on, every building has a yard** of its own things (stock only while held), homes are dressed on their plots with fences by tier, and the roofs are drawn in pen and wash (`specs/building-yards.md`).

> ⭐ **A85 (2026-11-15): with the watercolour on, every finished building is painted** — its roof seen straight down, by material, lit by its facing, with a shadow and a door step; the market, stockpile, mill and well drawn by shape (`specs/building-roofs.md`). The rows below describe the tick off, which is unchanged.

**Every building today is the same thing**: a rotated footprint quad at 0.8× its extent, filled with its colour, a 2px
ink `#2a2018` edge (`VillageMap.cs:2217–2243`). There are **no per-kind shapes in the world** — kind is colour only.
Sizes: 3×2 town hall, barn · 2×2 granary, warehouse, market, farmhouse, library, mill · 2×1 house, huts, smithy, quarry,
mine, bakery, trading post · 1×1 forager's hut, forester's hut, fishing hut, well, stockpile.

### 5.1 States every building shares

| State | Stands in now | Needs | Blocked by | State |
|---|---|---|---|---|
| **Construction site** | Outline + a fill rising from one edge with progress, `#8f9aa8` / edge `#38424e`; harvest orange while the ground still needs clearing (`VillageMap.cs:283–292`, `:6739–6807`) | Staged art. `art/…asset-pipeline.jpg` shows **three stages: blueprint ghost, under construction, completed** — no spec asks for stages. **A53:** with the watercolour's canopy over the village, a site's outline also comes through the trees, dashed, in its own colours (`tree-sprites.md §2`) | B1, B4 | 🟨 |
| Placement ghost | Footprint quad in fine `#004c1b` / warned `#523e01` / refused `#7e1b1d` (`VillageMap.cs:3082–3260`) | — | — | 🟨 (functional; may stay drawn) |
| Demolition | `#b5714a` / `#6a310d`, the fill drains (`VillageMap.cs:283–292`) | Coming-down stages | B4 | 🟨 |
| **Condition: sound / worn / failing** | Three steps darker-and-duller (`Weathered`, `VillageMap.cs:87–102`) — every kind but the town hall and the stone bridge | Drawn wear or a tint | B9 | ✅ played (D560) as placeholder |
| **Ruin** | The third step, edges **dashed** (`VillageMap.cs:2236`); a ruin stays until mended or pulled down (`building-condition.md §4.5`) | Ruin art per kind | B4, B9 | ✅ played as placeholder |
| Abandoned home | 25% alpha, faded edge (`VillageMap.cs:7111–7151`) | — | B4 | 🟨 |
| Burning / burnt | ⬜ | — | B11 | 💭 |
| Snow on roofs | ⬜ — **specced nowhere**; `DESIGN.md §4` lists only "winter shaders" | Winter variant per kind | B6, B2 | ⬜ gap |
| **Door** | A darker notch `#4a3421` on the lane edge, homes only (`VillageMap.cs:111`, `:7148`) | Every building's door — the sim has doors on every footprint (D626); the **doors view (commit 5) is not built** (`doors.md`) | B4 | 🟨 homes / ⬜ the rest |
| Status rings | Idle `#024665`, full store `#5c3a01`, library "no room" (`VillageMap.cs:6836`, `:3542`, `:3352`) | — | — | 🟨 (UI-like; may stay drawn) |

### 5.2 Per kind

| Building | World fill now | Bar glyph (`BuildingGlyph.cs`) | Extra variants needed | State |
|---|---|---|---|---|
| House | `#b98a52` + door notch | ✅ glyph (but the brush places it — no bar button) | **Tiers** (B8); turned to any 1/64 (B4) | 🟨 |
| Granary | `#d8c56a` + stock crates | ✅ | Stock seen (B14) | 🟨 |
| Warehouse | `#8a7a63` + crates | ✅ | Stock seen (B14) | 🟨 |
| Market | `MarketColour` `#c98f4a` + crates | ✅ | Stalls, stock (B14) | 🟨 |
| Stockpile | ⚠️ draws in **MarketColour** — no colour of its own (`VillageMap.cs:262`) | ✅ | Stock piles — ✅ in `main` (A160), each good it holds as itself in its own bay, six sizes, `stock-piles.md` | 🟨 |
| Founders' cart | ✅ `HandcartColour` `#6b8a94` (Slice H, `handcart.md §8`) — a store quad in the cart colour, shared with the handcart; it borrowed `MarketColour` until then | — | A cart | 🟨 |
| Builder's hut | ⚠️ **falls through to MarketColour** (`VillageMap.cs:8203`, `_ => MarketColour`) | ✅ | — | 🟨 |
| Woodcutter's hut | `#9a6b3f` | ✅ | Log pile? | 🟨 |
| Forager's hut | `#5aa04a` (the berry colour) | ✅ | — | 🟨 |
| Forester's hut | `#2f6b3a` (the tree colour) | ✅ | — | 🟨 |
| Farmhouse | ⚠️ **falls through to MarketColour** | ✅ | — | 🟨 |
| Fishing hut | `#6badc7` (the river, lightened) | ✅ | Drying racks, a boat? | 🟨 |
| Hunter's lodge | ⚠️ **falls through to MarketColour** | ✅ | Hides drying? | 🟨 |
| Smithy | Its trade colour | ✅ | Forge glow / smoke | 🟨 |
| Quarry | Trade colour + worked floor | ✅ | The face grows | 🟨 |
| Iron mine | Trade colour + floor + seam palisade | ✅ | Mine mouth | 🟨 |
| Mill | Trade colour | ✅ | **Watermill vs windmill** (B8) | 🟨 |
| Bakery | Trade colour | ✅ | Oven smoke | 🟨 |
| Workshop (D678) | Trade colour (fresh-sawn oak, `TradeGlyph.ColourOf(Carpenter)`) | ✅ a hut with a wheel leaning on its wall | A saw-pit, shavings; the cart itself is drawn by Slice H (`handcart.md §8`, `VillageMap.HandcartColour`, §6 below) | 🟨 |
| Barn | Trade colour + cattle on its tiles | ✅ | **Tiers** (B8), hay | 🟨 |
| Trading post | Trade colour + the boat docks here | ✅ | Jetty | 🟨 |
| Library | `#6a7fc9` | ✅ | — | 🟨 |
| Town hall | `#b9b2a6`; never weathers | ✅ | — | 🟨 |
| Well | `#8d8577` + a water dot | ✅ | — | 🟨 |
| Wooden bridge | ✅ **Painted (A175, `painted-bridges.md`)**: planks on trestles with a post-and-rail each side, worn / failing / fallen in painted; with the tick off, the deck quad `#8a6a48` + plank lines | ⚠️ **grey square** — no glyph, no colour (`BuildingGlyph.cs:89`, `:327`), and it *is* on the Works tab | Condition (built) | 🟨 / ⬜ glyph |
| Stone bridge | ✅ **Painted (A175)**: setts between parapets on pointed piers; with the tick off, the deck quad `#a8a49b` + joints; never weathers. Both going up, and wood set in stone: painted stages (A627, `painted-bridges.md §10`) | ⚠️ **grey square** | — | 🟨 / ⬜ glyph |
| Pasture fence | Traced lines with a gate gap (`VillageMap.cs:4247`, `:4476–4600`) | Grey square (brush-placed, no bar button) | — | 🟨 |
| Household plot fence | `#583b1d` lines, 35% alpha before the house stands (`VillageMap.cs:4219`) | — | Gate | 🟨 |
| Seam palisade | `#3f2d1a` lines + post dots, 35% while planned (`VillageMap.cs:4274`) | — | — | 🟨 |
| Longhouse | Retired id (D571) | Grey square | — | — (dead) |

### 5.3 Planned, not in the sim

💭 Cemetery (D35 — graves that grow), chapel/church, tavern, school, root cellar, smokehouse, tannery, kiln, mason's
yard and the rest of T1/T2 (`buildings-plan.md §4`); **the Shining Rock** gift *(✅ in the sim since D1115; painted on `art` at A439, `gifts.md §8`)*;
`TECH-EXAMPLE.md`'s 33 with no sim row (sawmill, brick kiln, dairy, brewery, smelter, glassworks, cathedral, the dock
and the rest). Each will need world art, a glyph and its own construction/ruin states.

## 6. Villagers

| Item | Stands in now | Variants needed | Blocked by | State |
|---|---|---|---|---|
| **A villager** | A dot, r max(3px, 0.2 tile), coloured by life stage — adult `#454135`, child `#02465f`, elder `#5d3900` (`VillageMap.DrawVillagers`); crowds fan apart; **a family at home is one dot on its roof** | Life stage ×3; facing/walk; per trade | B2 ✅, B4 ✅ (A31) | ✅ **built (A93, `villager-art.md §8`), merged into `main` (A94): people standing up, in the manner of illuminated manuscripts (mock E, Joe's pick of five, A90–A92) — trade by gown, hat and tool; load, coat, cold, cart; indoors not drawn** |
| Selection ring | `#59238e` | — | — | 🟨 (UI-like) |
| Meal mark | A bowl arc `#543d01` for 0.5 s (`VillageMap.cs:7888`) | — | — | 🟨 |
| Arrival chevron (nomads) | `#4e3f1b`, bobbing and fading (`VillageMap.WalkIn.cs:46`, `:367`) | — | — | 🟨 |
| Visible work | The view draws **no** work state on purpose — you read work from *where* a person stands (`trades-visibly-work.md:28`) | Working poses (chop, dig, reap)? | B4 | 🟨 by design |
| Carried goods | ⬜ — the sim tracks a carried load, nothing draws it | Per good | B4 ✅ | ✍️ A90: carried in front, the good's colour, a shape per good from concept sheet 10 |
| Tools in hand | ⬜ | Stone / iron | B4 ✅ | ✍️ A90: one tool a trade, held out while at work (B, C) |
| Clothing | ⬜ — the coat is in the sim (D667), not on the map | Per garment | B13 | ✍️ A90: the coat a moss mantle; the wool coat later (§15) |
| Cold, going in | ⬜ — `SeekingShelter` looks like any walk | — | — | ✍️ A90: a cold-blue arc over the head |
| Teacher's colour | ⚠️ none — `TradeGlyph.ColourOf` falls through to the modder's grey (D752 added the trade) | — | — | 🟨 on the map the painter holds `#4a5ea8` (A93); ⬜ **the systems lane's one line in `TradeGlyph.cs`**, so the Professions panel and the school's glyph agree |
| Portrait | ~~⬜ by design~~ painted from tinted parts, as the figure is dressed (A548, `villager-portraits.md`) | — | B12 | ✅ merged and pushed (A549) |

## 7. Animals

| Item | Stands in now | Variants needed | Blocked by | State |
|---|---|---|---|---|
| **Cattle (kept)** | Discs `#e6dcc4`, edge `#5a3424`, drifting on the barn's tiles above 7 px a tile (`VillageMap.cs:7184–7275`) | Calf (the herd is a count, so ages are not drawn); grazing; winter in the barn | B1, B4, B10 | 🟨 |
| Wild game | Brown discs `#573c13` on 1 woodland tile in 24, roaming, toggleable (`VillageMap.cs:7300`, `:7409`) | **No species** — *"models eventually"* (`hunting.md §9`) | B5, B10 | 🟨 |
| Fish | ⬜ | Subtypes deferred | B10 | ⬜ |
| Other livestock / wild species | ⬜ | `TECH-EXAMPLE.md` names 24 more: ox, horse, donkey, dog, pig, sheep, goat, chicken, duck/goose, alpaca, yak, pigeon, bees, silkworms; deer, elk, caribou, bison, ibex, boar, rabbit, beaver, fox, pheasant | B10 | 💭 |
| Animal card / portrait | ⬜ — there is no animal card (`Main.Cards.cs:31–49`); the herd is numbers on the barn's card | — | B10 | ⬜ |

## 8. Small world objects

| Item | Stands in now | Variants needed | Blocked by | State |
|---|---|---|---|---|
| **Heaps / goods on the ground** | Square chips in the goods colour, ink edge, side by side beside a building (`VillageMap.cs:7526–7631`) | Per good; **amount** (no size variant today) — ✅ piles in `main` with the watercolour on (the good as itself on a wash of its colour, six sizes, above the trees; today's chip below 7 px), `stock-piles.md` (A159–A160) | B1, B4 | 🟨 |
| **Store stock** | A crate per good, height = fill, snapped to a quarter turn (D417–D423) — ✅ **with the watercolour on, each good as itself in the store's yard (A442, Joe's S1)** | Goods arriving and leaving (B14) | B14, B4 | ✅ A442 |
| Boulders and ore lumps | Discs `#cdc6b8` / `#5c3424`, 2–4 a tile; a worked face has one fewer, cut to 0.6 (`Meshes.cs:471–498`) | Unworked / worked | B6 | 🟨 ⭐ **A62 approved;** 🔨 **A60 built (✍️ A59, `painted-deposits.md`)** — painted rocks from an atlas, a band a kind named in `looks/node_sprites.tres`, worked drawings, winter snow; for Joe's eyes |
| **Trading boat** | 6-point hull `#7a5636`, triangle sail `#efe6d2` (`VillageMap.Boat.cs`) — ✅ **painted with the watercolour on (A439, `trade.md §4.4`):** a covered barge kin to Tobin's wagon, a wake, rocking, lying alongside the bank tied up with its tilt rolled back (`VillageMap.BoatPainted.cs`, `textures/buildings/boat/`) | Arriving / docked / leaving (built) | B4 | 🔨 A439, for Joe's eyes |
| Fishing boats | ⬜ | — | — | ⬜ |
| Overland caravan, cart road | ⬜ | — | blocked on carts (`trade.md §4.7`) | 💭 |
| Smoke, fire, chimney | ✅ **merged (A139, A140, `indoors-and-smoke.md`)** — watercolour puffs from painted chimneys while firewood burns: homes and the school in winter, the forge, the oven | Forge glow, oven light | B11 | ✅ |
| Tools on the ground | ⬜ | — | — | 💭 |
| **The handcart** (Slice H, `handcart.md §8`) | ✅ placeholder: `HandcartColour` `#6b8a94` three ways — a chip beside the home in the heap chips' geometry with its axle across it when parked (`VillageMap.DrawParkedCarts`), a small rectangle trailing the pushing villager's dot against their heading (`DrawTheCartBehind`), a crate in the warehouse like any good | A drawn cart: wheels, a bed, a load | B1, B2 | 🟨 |
| Doorsteps and the plaza | Drawn by the trail network (D605) | — | B6 | 🟨 |
| Graves | ⬜ | Growing cemetery (D35) | — | 💭 |

## 9. Overlays (probably stay drawn — listed so nothing is forgotten)

Zone fills and dashed edges (residential, harvest, destroy, work ground — `VillageMap.cs:295–369`, `:4643–4840`); the
**paths** — worn `#8c7457` and packed `#8a7056` trail meshes with tapered ends and junction discs (`Meshes.cs:761–883`),
which are world art as much as overlay (B6) — 🔨 **with the watercolour on, painted into the ground as worn dirt tracks
with a pen line down each side (A72, `specs/painted-paths.md`, Joe's *"B, painted track"*), the pen lightened (A73), ⭐ merged (A74); 🔨 **A82: lightly worn ground a trampled trail (concept sheet 08, tier II), packed the footpath (III)**; the mesh stays the
flat map's; the wear debug wash; the brush preview; the selection outline; the
gathering-radius ring; home-to-work route lines. All 🟨, all functional. Whether paths become painted ground is B6's.

## 10. Icons and portraits (UI)

| Item | Stands in now | Variants needed | Blocked by | State |
|---|---|---|---|---|
| **Building glyphs** (bar, cards) | 14px code-drawn silhouettes on a parchment chip with an ink edge (`BuildingGlyph.cs:139–312`), 22 kinds drawn (the workshop's wheel, D678) | Locked / held / lit; one per kind | B1 | 🟨 — ⚠️ **bridge and stone bridge are grey squares** |
| **Tool glyphs** | Code-drawn (`ToolGlyph.cs:120–210`): paint land, move, demolish, take back, empty, destroy, harvest trees/stone/iron/all, unmark | — | B1 | 🟨 — ⚠️ the drawn Cancel X is unused; the Cancel button is text (`Main.cs:7448`) |
| **Trade glyphs** | Code-drawn, all 17 trades (`TradeGlyph.cs:105–245`; the carpenter's cartwheel, D678); used only in the Professions panel | Could go on cards and the roster | B1 | 🟨 |
| **Goods icons** | **No shapes — a colour chip only** (`GoodsPalette.cs:30–61`, `Main.cs:4518`, `:4529`) | One icon per good (14) | B1 | 🟨 — ⚠️ **iron tools and hay have no colour** (drab grey; iron tools reads as tools) |
| Roadmap goods (coal, cloth, ale, medicine…) | A blank 10%-white chip (`Main.cs:4439`) | — | — | ⬜ |
| Moment marks | 26px code-drawn: nomads, bridge, none (`MomentGlyph.cs:41–63`) | One per moment kind | B1 | 🟨 |
| Season / date | **Text only** (`Main.cs:2949`) | 4 seasons | B1 | ⬜ |
| Speed controls | Text buttons Pause/1x…20x (`Main.cs:5432`) | — | B1 | ⬜ |
| Tabs and category chips | Text (BUILD/REMOVAL/HARVEST; All/Works/Food…) | — | B1 | ⬜ |
| Alerts | ⚠ text glyph, ⛔ emoji in the log, amber numbers | Warning / death / shortage | B1 | 🟨 — ⚠️ **font-dependent, against the code's own reason for drawing icons** |
| Card controls | Unicode ⋮⋮ ✎ ⌖ ✕ ✓ − + ▸ ▾ ⠿ (`Main.Cards.cs:365–392`; `Main.cs:6268`, `:6283`) | — | B1 | 🟨 — ⚠️ same font dependence |
| Need pills, status light | Rounded StyleBox, green/amber; 8px ColorRect (`Main.Cards.cs:404`, `:1823`) | — | B7 | 🟨 |
| **Building portrait** (card) | The footprint quad in its map colour, turned, weathered, dashed when ruined (`Main.Cards.cs:3197–3259`) | Follows the building art | B2, B4 | ✅ counted done by `the-cards.md` — as a rectangle |
| Villager portrait | Painted from 109 tinted parts, with pen-work round the ring; card 92, page 132, its tree 60 (A548) | — | B12 | ✅ merged and pushed (A549) |
| Animal portrait | ⬜ | — | B10 | ⬜ |
| Town hall collections (every crop, tree, fish, animal, building) | ⬜ | Catalogue icons for each | — | 💭 `town-hall.md §5` |

## 11. Panels, chrome, minimap, tech tree

> 📋 **The UI's image assets, one spec sheet (A98): `specs/ui-assets.md`** — chrome, controls, 16 goods, 29 buildings,
> 18 trades, 12 tools, seasons, alerts, moments, screens; ≈ 160 files. Covers §10's icon rows too.
>
> ✍️ **Specced and mocked (A96): `specs/ui-art.md`** — what the UI is today (§2 there, read off the code at 65818ff),
> the lane seam it needs (§4), three looks measured (§5), Joe's four calls (§6).
>
> 🔨 **A second look, "Oak" (A573–A577, `specs/alternate-ui.md`), switched in the Dev panel:** step 1 built on `art`, not merged —
> 17 parts painted in Photoshop (`textures/ui/oak/`: window frame and head band, card and selected card, plaque ×3, tab ×2, square ×2,
> badge, chip ×2, scroll grabber ×3). Nothing in it is drawn in code but text (the badge's *!*). The top strip and the build bar keep
> the parchment's painted band until steps 2–3; the alert and the People list's portraits are steps 4–5 (mocked, not painted).
> ⭐ **Steps 2–3 since (A579–A583):** the top boards and the dial (7 parts) merged; the build bar's tray, crest, two tiles and its
> dividers' groove (5 parts, A583) built on `art`, all painted — the tray's words and Menu's ≡ are text, the new mark's stroke the
> parchment's painted underline tinted for the wood. 29 parts in all. ⭐ **On paper since A591** (pass 6): the tray repainted as paper in a
> walnut frame with square filigree ends, `paper_rule` and `paper_held` in place of the tiles and the groove — the words, Menu's ≡ and
> the flyouts' ▴ are text, the new mark's stroke the parchment's own; 28 parts. ⭐ The sign repainted as his Fernhollow (A593): the board,
> the acanthus and the ribbon — the name and the dotted date are text. ⭐ Pass 7 (A596): `board_dark` gone (the speeds on paper; 36 parts in `OakLook.Parts`);
> mocked, awaiting his approval before they are painted in: the bar's centrepiece in iron, a held build button four ways, thinner
> plaques and cards, the alert's divider as a countdown (`altui.jsx`, `png-p7/`).

| Item | Stands in now | Needs | Blocked by | State |
|---|---|---|---|---|
| **Theme and font** | ⬜ — Godot's default theme and built-in font; no `[gui]` section, no `.tres` theme, no font file. TechTreeView's "bold" does nothing (no bold face) | A theme, a font (and a bold) | B7 | ⬜ |
| Window / card skin | ✅ the walnut frame and the slimmer card, lapis bead when selected (`UiLook.Panel`, `Card`; `alternate-ui.md`, A577; every window since A628, the small boxes in the card's since A632) | — | B7 | ✅ |
| Moment modal, passing banner, tech nodes | Godot's **default** panel (`Main.cs:2735`, `:2655`; `TechTreeView.cs:123`) | The game's skin at least | B7 | ⬜ |
| All controls (buttons, checkboxes, sliders, progress bars, tooltips, popups, the roster tree) | Default theme | — | B7 | ⬜ |
| Cursor | ⬜ — the OS arrow; `Move` shape on grips only | Per tool (brush, demolish, harvest)? | B1 | ⬜ |
| ~~**Minimap**~~ | ~~Terrain baked 1px a tile; marks are ink-edged squares in **three colours only** — homes, stores, workplaces (`Minimap.cs:114`, `:189–219`)~~ | ⛔ nothing to paint: the minimap removed at Joe's word (D1379, 2026-12-23: *"remove 'the valley' mini map function from the game and from the menu"*) | B7 | — |
| **Tech tree view** | Default-theme cards 176×160; known = fixed green (`TechTreeView.cs:35`); fogged = 45% + "?" | Spec: known in **its building's colour**, fogged as a **grey silhouette** (`tech-tree-map.md §3.6`); no glyph on the cards though `BuildingGlyph` could supply one | B1, B7 | 🟨 — ⚠️ not to its own spec |

## 12. Title and menu art

| Item | Stands in now | Needs | Blocked by | State |
|---|---|---|---|---|
| Title backdrop | The newest save's real valley, re-baked live, dimmed band down the left (`TitleScreen.cs:95`, `:163`) | — | — | ✅ to spec (`title-and-pause.md §1`) |
| **Logo** | The label *"Kith"*, 56pt, default font (`TitleScreen.cs:177`); the spec asks no more | A wordmark (and a name) | B1 | 🟨 |
| New-game screen | Flat dark backdrop, live valley preview, ringed camp (`NewGameScreen.cs:143–208`) | — | B7 | 🟨 |
| Pause | ✅ the window's walnut frame over a brown dim (`UiLook.PauseSheet`, A596) | — | B7 | ✅ |
| Settings, saves | Default rows in a PanelSkin window | — | B7 | 🟨 |
| **App / window icon** | ✅ **Kith's seal** (A222, `logo.md`): `icon.png` (`config/icon`) and `icon.ico` (`config/windows_native_icon`); the Godot logo deleted. No `export_presets.cfg` today — a preset's `application/icon` is the `.ico` | An app icon (.png + .ico) | B1 | ✅ |
| Boot splash | ⚠️ Godot's default splash (no `boot_splash` setting) | A splash | B1 | ⬜ |

## 13. What is finished

- ✅ **The grass look** — masks v06, the season atlas, strength 0.80, jitter 0.15, 63 tiles a repeat, macro variation,
  hex tiling with the height blend (`looks/grass_approved.tres`; `grass-look.md`, D632–D633). Covers the grass layer
  only, and **only in the lab**. Not paper grain (0.15 is a placeholder), not snow, not any other ground kind.
- ✅ **The world palette, for legibility** — parchment ground (D635), the three-band rule and re-picked palette
  (D637–D639), `tools/legibility/check.py` at 0 failures. *Approved colour, not approved art.*
- ✅ **Played and approved as placeholders, not as art:** the condition look (D560), store crates (D418), villager cards
  (D433), turned footprints (D652), the title backdrop.
- Everything else is 🟨 or ⬜ above. *(As at D653. ⭐ Since: everything §16 lists and the pieces before it each row names; what is left is §17, A442.)*

## 14. Cheap gaps found on the way (none fixed — this is read-only)

1. **Bridge and stone bridge have no bar glyph** — grey squares on the Works tab.
2. **Iron tools and hay have no goods colour** — drab grey; iron tools is close to stone tools.
3. **The builder's hut, farmhouse and hunter's lodge have no world colour** — they draw as markets, the bug D449 fixed for
   the quarry. **The stockpile and the cart** also draw in the market's colour (`ColourOf(StoreKind)`).
4. **The minimap marks only three things**, and a site looks finished. ⛔ *Moot: the minimap removed at Joe's word (D1379, 2026-12-23: *"remove 'the valley' mini map function from the game and from the menu"*).*
5. **The tech tree view is not to its own spec** (known colour, fogged silhouette).
6. **Unicode symbols as icons** throughout the cards and windows — the font dependence the code rejects for goods.
7. **"No image assets" is cited to a decision that does not say it** (B1) — ✅ **resolved, D654**: images are allowed and the citations are corrected.

## 15. ⭐ Phase 6's art — the running list (Joe, A90; kept current from each systems spec, D774)

Joe: *"take note of the systems work being done and all of the buildings and art pieces that will have to be created for
that."* In `DESIGN.md §4`'s D750 order. **Every systems spec now names the buildings, goods and villager states it adds
in a section of its own (D774)**; this list copies from there and is corrected when a spec moves. ⚠️ **Rows marked
*not specced* are read off §4's one-line entries and are guesses until their spec is written** — and the *systems
complete* review (D774, after water) will add more, upgrade tiers and tech unlocks among them.

| # | Systems piece | Where it stands | Buildings | Goods / icons | Professions | Villager states and things on the map |
|---|---|---|---|---|---|---|
| 1 | **The school** | ✅ built and merged (D752–D769), played (D773). **A442:** the roof painted with its stove's chimney, smoking in winter (A139). **A445:** its yard, the playground — hopscotch, a hoop, a ball, the bell, the stove's wood by level (`building-yards.md §3.5`, Joe's S1) | **the school** — ✅ its own yard since A445 *(until it ⚠️ painted by the default — a shingle roof, no yard)*; no bar glyph (`BuildingGlyph` *Unchosen*) | — | **the teacher** — ⚠️ no trade colour (A90 call 4) | `WalkingToSchool`, `AtSchool`, `Teaching` (indoors — A90 call 3); children in coats from five (D767) |
| 2 | **Water as a household need** | ✅ merged and pushed (D775–D783). **A442:** nothing of its own asked of the art lane beyond the well, painted by shape (A85) | the well (exists) | none — water is the household's, not a good (call 1A) | — | **drawing water at the river bank** (new); **carrying water home** — a pail, or a yoke and two pails (new: the first thing carried that is not a good); the well's lane worn by the existing path wear |
| 3 | **Morale** | ✅ W2 contentment merged and pushed (D797–D811). **A442:** the tavern painted (A199–A204); no chapel in the sim yet | the levers, `tech-tree.md §9.10`: **a tavern and inn**, **a village chapel** (and the cemetery D35 gives a shape) | — | (tavern keeper, priest — not named) | **leaving the village** — the one new mechanism: a departure walked out, the arrival chevron's reverse (a bundle on the back?); ⛔ no morale bar or face (`morale.md §5`: sentences on the card only) |
| 4 | **Beer** | ✅ W3 merged and pushed (D834–D850). **A442:** the brewery and the tavern painted, the cask carried (A199–A204, `tavern-and-brewery-art.md`, `tavern-figures-art.md`); ale's and the brewer's icons and colour `#9a5e14` Joe's (A181–A183), the colour's last stand-in note gone (A442) | **a brewery** | **beer / ale** (today a blank roadmap chip, §10); barley if wheat is kept for bread | **a brewer** | carrying a cask (sheet 10's barrels); the tavern's stock |
| 5 | **Health, diet first** | ✅ W6 merged and pushed (D932–D997). **A442:** the herbalist's hut, herbs and remedy (A324–A327, `herbalist-art.md`), the herbalist's poses (A329–A349), sick on the map (A320–A322, `sickbed-art.md`), the amber pill and three faces (A309–A318), the infirmary (A362–A368, `infirmary-art.md`) | **an infirmary**; an herb garden? | **medicine / herbs**; the diet's four food groups (grain, meat, fish, fruit/herbs) as marks on the card | **an herbalist** | **sick** — a state that must read on the map before it bites (§1.1, Phase 6's gate item 6); graves |
| 6 | **Drought, then fire and blight** | ✅ W8 merged and pushed (D1007–D1024). **A442:** all painted — the dry year (A373–A377, `drought-art.md`), blight (A378–A381, `blight-art.md`), fire, its two phases and the fades (A383–A389, `fire-art.md`) | irrigation? a firebreak? | — | — | **dry ground** (B11) and the year's warning on the map; **a building on fire**, smoke, **burnt** (a ruin per kind, §5.1); **a blighted field** (§4); villagers carrying water to a fire? |
| 7 | **The town hall's tabs and the knowledge screen** | ✅ W13 merged and pushed (D1120–D1125). **A442:** the Records window draws in stand-in inks (`town-hall.md §12.10`) and Joe does not love its design (D1125) — the art lane's, not started (§17) | — | **an icon for every crop, tree, fish, animal, technique, building and first master** (the collections, §10) | — | the founders' page, charts, the knowledge screen — **the UI piece's**, after the villagers |
| 8 | **Warm clothing — sheep and wool** | ✅ W10 merged and pushed (D1036–D1068). **A442:** sheep, shearing a sheep at a time and at the fold, wool and the oatmeal wool coat painted (A397–A414, `warm-clothing.md §13`) | a fold or shearing shed? (not decided) | **wool**; **the wool coat** | spinner / weaver? (not decided) | **sheep** — a second herd (§7), shorn and unshorn; **shearing**; **a wool coat** on the villager, apart from the leather coat's moss |

## 16. ⭐ Painted since A222 (A442, 2026-12-10)

Read off the A entries A223–A441 (`docs/decisions/A0200-A0299.md`, `A0300-A0399.md`, `A0400-A0499.md`, §7) and checked
against `main` at `5d485809`. Every piece here was played and merged into `main` at Joe's word; its entry and spec hold the
reasoning. With the watercolour off, each keeps the stand-in it replaced (on purpose: that is the tick's promise).

| Piece | Entries | Spec |
|---|---|---|
| Kith's seal on the title, the app icon, the wax button (then taken off) | A223–A226, A241–A244 | `logo.md` |
| The title's picture: the newest village, aged like a painting; *Continue* lifts the paint into the game | A228–A240 | `title-screen-art.md`, `title-snapshot.md` |
| Paper in the library walker's hand | A245–A247 | `library-paper-art.md` |
| The night view and lit houses; the newcomer's chevron pale by night | A249–A254 | `night-view.md` |
| The gold seal on new items, then the new item's mark in red | A255–A258, A270–A273 | `gold-seal.md`, `new-mark-red.md` |
| The building's picture on its window | A260–A263 | `building-portrait.md` |
| The land's height as a map | A265–A268 | `topography.md` |
| Fishing you can watch | A275–A278 | `fishing-animation.md` |
| Varied work: the quarrier, miner, woodcutter, forester, forager, builder, farmer, hunter, herdsman | A280–A302 | `varied-work.md` |
| Bushes and animals — the cattle and the woods' game side-on, the berry patches | A298, A302 | `bushes-and-animals.md` |
| The trees in a gentle wind; the floor's fade under a changed tile | A299–A300, A302 | `tree-sway.md`, `ground-fade.md` |
| The "Kith" wordmark lockup | A301–A302 | `logo.md §10` |
| The cemetery: the ground, hedge, lychgate, graves, the dead under a cloth; then its seasons, snow, wear, icons, the groundskeeper and the mourners; the lychgate on the door's wall | A285–A288, A351–A360 | `cemetery-art.md`, `cemetery-leftovers-art.md` |
| The great library round its garden court | A304–A307 | `great-library-art.md` |
| W6: the amber pill and three faces, the two warnings' faces, sick on the map; the herbalist's hut, herbs, remedy and poses; the infirmary | A309–A349, A362–A368 | `sickbed-art.md`, `herbalist-art.md`, `infirmary-art.md` |
| W9: gravel and cobbles, the stakes and the heap, the ageing, the five icons; his two finds redrawn | A334–A338, A391–A395 | `paving-art.md` |
| The build cards — all 37; the roads' cards | A340–A343, A432–A434 | `build-cards-art.md` |
| Fields at the river's edge and the bridge in the stream | A370–A372 | `painted-crops.md`, `painted-bridges.md` |
| W8: the dry year, blight, fire in two phases; the fields' and buildings' fades; the well's circle | A373–A389 | `drought-art.md`, `blight-art.md`, `fire-art.md`, `field-fade.md` |
| W10: sheep, the shearing a sheep at a time and at the fold, the herdsman's poses, wool and the wool coat | A397–A414 | `warm-clothing.md §13` |
| The beasts' pictures in the trade window | A416–A420 | `trade-window-art.md` |
| W11: Tobin the carter and his wagon; his track the packed lane (T1) | A422–A423, A432–A434 | `caravan-art.md` |
| The nomad band's wave | A424–A426 | `nomad-wave-art.md` |
| The market stall on the map | A428–A430 | `market-stall-art.md` |
| Stones and bushes fading out | A432–A434 | `scenery-fade.md` |
| W12: the fountain, its water moving; the Shining Rock; the two gifts' cards and icons | A436–A440 | `gifts.md §8`, `§12` |
| The trading boat — a covered barge, alongside at the post | A439–A440 | `trade.md §4.4` |
| The animals painted in watercolour — every kind but Tobin's oxen and the chick (Stonebridge notes) | A550, A552 | `beasts-painted.md` |
| The field's headland — turned earth painted along every field's edge (Stonebridge notes) | A554 | `painted-crops.md §11` |
| The barn's post and rail, smoothed through the tile steps, under the leaves (Stonebridge notes) | A555 | `pasture-rail.md` |
| The quarry's and the mine's floors painted, and the palisade's stakes (Stonebridge notes) | A556 | `pits-painted.md` |
| Every household fence in woven wattle, after Joe's reference (Stonebridge notes) | A557 | `building-yards.md §4.3` |
| The family tree's pieces — ribbons living and dead, the couple's knot, boughs and sprigs, the line's banner, the bud (painted, not yet wired; not yet merged) | A448 | `family-tree-art.md` |

**`Main.UiIconsProbe.ArtAwaited` is empty** (checked at A442): its last two names, the fountain and the Shining Rock, came
off at A439 with their icons. Nothing is awaited by the probe's `ui icons:` line.

## 17. ⭐⭐ AWAITING PAINT — the standing register under Joe's rule (A563; every row read against the code again at A619, 2026-12-24)

> **Joe's rule (A561, `CLAUDE.md`):** *"Everything you see is painted."* A thing on the map or in the windows is not finished while it is
> drawn in code; it goes mock → his approval → a Photoshop watercolour. **This section is the list of what is still drawn**, and every row
> stays until its painting is in the game. A systems stand-in is added here the day it lands, marked ⏳.
>
> **Key:** ⏳ awaiting paint, all of it drawn · 🖌️ part painted, and the row says what is still drawn · ✅ painted, row kept as the record ·
> ⚪ stays drawn (a tool, not the world) · ➖ nothing there to paint. **Bn** at a row's end is its batch (§17.0). A row counts as left while
> it is ⏳ or 🖌️; the count is `grep -cE '^([0-9]+\.|-) (⏳|🖌️)'` over §17.1–§17.10. Files are in `src/Kith.Game/`.
>
> **Source:** the coordinator's read-only audit of 2026-12-21 (A563: 152 things, 124 to paint, 28 that stay), then A619's reading of each row
> against `art` at `b4752e6c`, the watercolour on, both looks. What A619 corrected: the dry banks draw nothing of their own (a mask that keeps the
> river from under a building); the orchard's picking ladder is drawn (the row said painted); the infirmary's and smokehouse's roofs and the house
> rebuild are painted; the workplace yards are one row each, as the audit numbered them; nine things no list had are added (*new, A619*).

### 17.0 What is left, and the batches (A619)

**82 rows are left (A643; 101 at A639, 105 at A631, 108 at A621, 113 at A619): 51 drawn entirely in code, 31 painted in part.** Two are the villagers and Tobin (item 2), so **80 are this piece's**. By place: people 12, animals 6, buildings and sites 16, ground and nature 8, objects and goods 24, effects and weather 11, overlays 4, the windows’ icons and chrome none, the windows’ charts 1. Joe's *"80"* was a rough count, and the audit's 124 was before two dozen were painted and the yards were told apart. Most are small: many are one painting that clears several rows (a yard's ground, a basket, a trough, a bench). The batches run in the order of how much Joe sees them in play, by what stands in his last twenty-five saves.

| Batch | What Joe would see painted | Rows |
|---|---|---|
| **B1 · Round every house** ✅ *painted, A620, A621 (`awaiting-paint.md`)* | nothing left | — |
| **B2 · The ground of every work yard** 🎨 *painted, A620* | left: the paving outside the library | §17.5: 1 |
| **B3 · Goods lying in the open** ✅ *painted, A631 (`stock-piles.md §12`)* | nothing left | — |
| **B4 · The windows' small parts** 🎨 *painted, A643 (`awaiting-paint.md §5`)* | left: the picture on the card of a bridge, the fountain, the Shining Rock and a holding pen | §17.10: 1 |
| **B5 · The yards in most villages** 🎨 *round one mocked, A646, waiting for Joe's picks (`awaiting-paint.md §8`); round two: rows 17's farmyards, 21, 24 and §17.3's* | the fisher's dock, net and creels; the forager's, forester's and hunter's things; the barn's rick, trough and sty; the farm's tools; the smithy; the tavern and brewery; the school's playground; the well's trough | §17.5: 2, 4–7, 9, 15, 17, 20, 21, 24, 35 · §17.3: 19, 22, 25 |
| **B6 · Buildings with no painted version** | the town hall, the quarry hut, the mine hut, the great library and its court, the founders' cart, the granary's hoist | §17.3: 1–4, 11 · §17.5: 19 |
| **B7 · Small creatures** 🎨 *the birds painted, A639 (`awaiting-paint.md §6`)* | left: bees, leaping fish, the deer's carcass, fleeces | §17.2: 8–11, 13 |
| **B8 · Building work** | a site on rough ground, repairs, pulling down, a building waiting to be set down | §17.3: 14, 15, 16 |
| **B9 · Smoke, light and small signs** | chimney smoke, steam, fire smoke, the night's glow and lit windows, snowflakes, the bubbles and tags over heads and roofs | §17.6 · §17.7 · §17.1: 12, 15 |
| **B10 · People's work** | the fishing line and net, the stone at the face, the log on the block, seed and arrow | §17.1: 5–8 |
| **B11 · Bridges and fountain** | bridges' stone and timber below the deck, the fountain's lines | §17.3: 20, 21 |
| **B12 · The cemetery** | the graves, stones, hedge and gate; the dead under their cloth, the bier, the open grave | §17.3: 12 · §17.1: 9–11 |
| **B13 · The rarer yards** | quarry, mine, carpenter, bakery, tailor, library, herbalist, infirmary, creamery, smokehouse, sawpit, mason, clay pit, kiln, orchard, apiary | §17.5: 10–14, 22, 23, 25–27 · §17.3: 13 |
| **B14 · The land itself** ⚠️ | the river, worn paths, roads, lying snow, the pen marks on the hills, the edge past the valley — always in view, but each is a look Joe approved as it stands, so this batch starts with his yes | §17.4 |
| **B15 · Shadows** ⚠️ | under people, beasts and buildings — soft shapes that follow whatever casts them; the art lane's advice is that they stay drawn, and it is his to say | §17.1: 3 · §17.2: 12 · §17.3: 24 |
| *Not in a batch* | the villagers and Tobin: his item 2, a piece of its own (`villagers-painted.md`) | §17.1: 1, 2 |

### 17.1 Map: people
1. 🖌️ Every villager (`PersonPainter.cs`, `VillageMap.People.cs`). Painted: adults and children walking hands free, from the kit (A569). Drawn: elders, anyone standing, sitting or at work, every tool, load and handcart in use. Large. **Joe's item 2** (`villagers-painted.md`, stages 2–5).
2. 🖌️ Tobin (`VillageMap.Wagon.cs DrawTheCarter`). Painted walking; drawn standing. Small. **With item 2.**
3. ⏳ Foot shadows (`VillageMap.People.cs TheShadow`). Small. B15
4. ⚪ A coloured dot for a figure not drawn yet, one frame (`DrawThePeople`).
5. ⏳ Fishing line, float, rings, splash, fish, net (`VillageMap.Fishing.cs`). Small. B10
6. ⏳ Stone or ore stack and wedge at the face (`VillageMap.FaceWork.cs`). Small. B10
7. ⏳ Log round, split halves, wedge at the block (`VillageMap.Splitting.cs`). Small. B10
8. ⏳ Sower's seed, hunter's arrow (`VillageMap.Rhythm.cs`). Small. B10
9. ⏳ Hand-bier and cloth (`VillageMap.Cemetery.cs DrawTheBier`). Small. B12
10. ⏳ The dead under a cloth, waiting or by the gate (`VillageMap.Cemetery.cs`). Small. B12
11. ⏳ Open grave, its heap of earth, posies (`VillageMap.Cemetery.cs`). Small. B12
12. ⏳ Meal mark, a bowl over the head (`VillageMap.cs DrawTheMealMark`). Small. B9
13. ⚪ Chevron over arrivals (`VillageMap.WalkIn.cs`).
14. ⚪ Selection ring at the feet.
15. ⏳ The blue shiver lines beside someone cold (`PersonPainter.cs ShiverMarks`) — *new, A619.* Small. B9

### 17.2 Map: animals
1. ✅ Tobin's oxen, every side (`VillageMap.TeamPainted.cs`, `VillageMap.TeamViews.cs`) — painted, A567, A570.
2. ✅ Beasts in the holding pen (`VillageMap.Pens.cs`) — painted, A564.
3. ✅ Droves on the road (`VillageMap.Droves.cs`) — painted, A564.
4. ✅ Chicks (`VillageMap.Farmyard.cs DrawAHen`) — painted, A639.
5. ✅ Flying mallards (`VillageMap.Ducks.cs`) — painted, A639.
6. ✅ Geese, flocks, crows in flight, and their shadows (`VillageMap.BirdsPainted.cs`) — painted, A639.
7. ✅ Crows on fields (`VillageMap.Birds.cs DrawTheCrows`) — painted, A639; the ones at a carcass with them.
8. ⏳ Bees (`VillageMap.Apiary.cs DrawTheBees`). Small. B7
9. ⏳ Fish leaping, splash, rings (`VillageMap.FishJumps.cs`). Small. B7
10. ⏳ Deer carcass: rot, bones, crows, stain (`VillageMap.Carcass.cs`). Medium. B7
11. ⏳ Fleece on the grass at shearing (`VillageMap.Beasts.cs`). Small. B7
12. ⏳ Shadows under painted beasts, Tobin's team and wagon with them. Small. B15
13. 🖌️ Wild fowl and rabbits (`VillageMap.Wild.cs`). Painted: the creatures. Drawn: reflections, ripples, the rabbit's shadow. Small. B7

### 17.3 Map: buildings and sites
1. 🖌️ Every roofed building (`VillageMap.Roofs.cs RoofDrawing`). Painted: thirty-eight kinds, three versions each (A609–A617, `building-versions.md`). Drawn, with painted roof faces under code ink: **the town hall, the quarry hut, the mine hut, the great library**, and a ruin's dashed eave. Medium. B6
2. 🖌️ Chapel and church (`VillageMap.Chapel.cs`). Painted: both, three versions (A617). Drawn: the bell and its beam, the tower's tall shadow, a ruin's stump. Small. B6
3. 🖌️ Great library's court (`Roofs.cs Cloister`). Painted: the benches, the sundial (A621). Drawn: lawn, paths, tree. Medium. B6
4. ⏳ Granary hoist, town-hall flag. Small. B6
5. ✅ Infirmary and smokehouse roofs — painted with their versions (A617).
6. ✅ Market's three striped stalls — painted, three versions (A615).
7. ✅ Market stall: awning, counter — painted, three versions (A615).
8. ✅ Stockpile's ground — painted, Joe's *"stockpile A"* (A602, `stockpile_ground.png`).
9. ✅ Mill: body, cap, turning sails — painted, three versions (A615).
10. ✅ Well: ring and water — painted, three versions (A615); the fountain too (A436, row 21). Its trough is §17.5 row 20.
11. ⏳ Founders' cart and its load (`VillageMap.Yards.cs Wagon()`). Medium. B6
12. ⏳ Cemeteries in three sizes: graves, stones, hedge, lychgate, grass, snow (`VillageMap.Cemetery.cs`). Large — the largest thing on the map still wholly drawn. B12
13. 🖌️ Apiary (`VillageMap.Apiary.cs`). Painted: skeps, bench, ladder, three versions (A617). Drawn: the honey crocks, the worn grass. Small. B13
14. 🖌️ Construction site (`VillageMap.SiteFrame.cs`). Painted: a roofed building's frame going up (A565). Drawn: the plain box on uncleared ground, under repairs and re-roofings and for kinds with no roof; the frame's string, earth and door notch. Medium. B8
15. ⏳ Demolition site. Medium. B8
16. ⏳ Free building waiting to be placed (orange box). Medium. B8
17. ✅ House rebuild — the painted house stands through it.
18. ✅ Holding pen hurdles (`VillageMap.PenPainted.cs`) — painted, A564.
19. ⏳ The barn fold's hurdles and stakes (`VillageMap.Fold.cs`); the pen's painted hurdle would do. Small. B5
20. 🖌️ Bridges (`VillageMap.Bridges.cs`). Painted: the deck, and every stage of one going up (A627). Drawn, on a finished one: footings, piers, piles, foam, stringers, parapets, shadow. Medium. B11
21. 🖌️ Fountain (`VillageMap.FountainPainted.cs`). Painted: ten paintings. Drawn: the pen lines over them. Small. B11
22. ⏳ Boat's mooring rope and stake (the boat is painted). Small. B5
23. ✅ The doorstep at every door (`VillageMap.HomeThings.cs StepAt`) — painted, A621.
24. ⏳ The flat shadow and wear washes about every building (`Roofs.cs`) — *new, A619.* Small. B15
25. ⏳ The snow line along a wattle fence (`VillageMap.Wattle.cs`; the fence is painted) — *new, A619.* Small. B5

### 17.4 Map: ground and nature
1. ✅ Berry bushes and their fade — painted, A560.
2. ✅ The falling tree's trunk — painted, A560.
3. 🖌️ River (shader `valley_terrain.gdshader`). Painted: the water's body (`ground_water.png`). Drawn: ink, ripples, currents, ice. Large. B14
4. ⏳ Pen marks over the painted grass: bank hachures, tuft dashes, streaks, height wash (shader). Large. B14
5. ⏳ Worn paths (shader `path_map`). Large. B14
6. ⏳ Roads: gravel, cobbles, joints, pegs, moss (shader `pave_map`). Large. B14
7. 🖌️ Lying snow and drifts (shader). Painted: on fields. Drawn: everywhere else. Large. B14
8. ➖ Dry banks and dry spots: a mask, no picture of its own (`VillageMap.DryBanks.cs`; the row was wrong).
9. ⏳ Dark wash along field edges (`VillageMap.Watercolour.cs`). Small. B14
10. ⏳ Edges of withered and blighted patches (`VillageMap.DryYear.cs`). Small. B14
11. ⚪ Ink frame round the valley.
12. ⏳ The flat colour past the valley's edge (`VillageMap.cs`) — *new, A619.* Small. B14

*The shader rows need painted textures the shader samples, not sprites: one piece of their own.*

### 17.5 Map: objects and goods
⭐ **Since A562 the shared yard things are painted** — log, log pile, firewood, planks, sawhorse, chopping block, stump, crate, barrel, sack,
stone, ladder and the washing's cloths, from one sheet (`textures/buildings/yard_things.png`). Rows 2–20 are the audit's own numbers, one a yard.
1. 🖌️ Bare yard ground under every workplace yard (`VillageMap.HomeThings.cs YardGround`). Painted: the worn earth of all thirty-one (A620, `yard_ground.png`). Drawn: the library's paving (`Yards.cs Paving`). Small. B2
2. 🖌️ Woodcutter's yard. Drawn: the chips. Small. B5
3. ✅ Builder's yard — everything in it is off the painted sheet.
4. 🖌️ Hunter's yard. Drawn: hide frame, hide, meat rack. Small. B5
5. ⏳ Forager's yard: three baskets, the herb rack. Small. B5
6. ⏳ Forester's yard: the seedling bed. Small. B5
7. ⏳ Fisher's yard: net frame, creels, fish rack, dock, its boat (*the boat added, A646*). Small. B5
8. ✅ Granary, warehouse, market and trading post yards, and the stalls' counters: the goods in them — painted, A631 (the granary's hoist is B6's).
9. 🖌️ Smithy's yard. Drawn: charcoal heap, grindstone, quench water, iron bars. Small. B5
10. 🖌️ Quarry's yard. Drawn: wheelbarrow. Small. B13
11. ⏳ Mine's yard: rails, tub, ore heap. Small. B13
12. 🖌️ Carpenter's yard. Drawn: chips. Small. B13
13. 🖌️ Bakery's yard. Drawn: the clay oven. Small. B13
14. ⏳ Tailor's yard: cloth line, dyed cloths, wool bales. Small. B13
15. 🖌️ Farmhouse's yard. Drawn: tool rack, barrow. Small. B5
16. ✅ The mill's yard — everything in it is off the painted sheet.
17. ⏳ Barn's yard: hay rick and rack, troughs, sty, coop, fleeces, pork barrels, egg baskets. Medium. B5
18. ✅ Library's yard: two benches, sundial — painted, A621 (its paving is row 1's).
19. 🖌️ Town hall's yard. Painted: bench (A621). Drawn: notice board. Small. B6
20. ⏳ Well's yard: the trough, the water in it and in the pail. Small. B5
21. 🖌️ Brewery and tavern (`VillageMap.Tavern.cs`). Drawn: copper, tun, casks; trestle, benches, cups, sign, the pot on its tripod. Small. B5
22. ⏳ Herbalist: path, beds, wattle, rack, shelf, and the same garden laid out while the hut goes up — cord, pegs, dug beds, seedlings (A622) (`VillageMap.Herbalist.cs`). Small. B13
23. 🖌️ Infirmary ward and its yard (`VillageMap.Infirmary.cs`). Painted: the yard's bench (A621). Drawn: beds, sheets, the sick, stove, shelf, sheet line. Medium. B13
24. 🖌️ School yard (`VillageMap.School.cs`). Drawn: ball, bell, hoop, hopscotch. Small. B5
25. 🖌️ Creamery and smokehouse (`VillageMap.Kitchen.cs`). Drawn: press, cheese board, churns; drying rack, kippers, flitches, and a chopping block and axe of its own though the sheet has one. Small. B13
26. 🖌️ Sawpit, mason's yard, clay pit, kiln (`VillageMap.Materials.cs`). Drawn: each one's own tools and heaps. Medium. B13
27. 🖌️ Orchard yard (`VillageMap.Apiary.cs`). Painted: the crates. Drawn: the picking ladder, baskets, fruit. Small. B13
28. ✅ House yards (`Yards.cs HomeYard`): woodpile, block, barrels, sacks, washing (A562), privy (A620), woodshed, sundial, water butt, bench, the line and its posts (A621) — painted.
29. ✅ Kitchen gardens: the beds and the five vegetables, sown, growing and ready (`VillageMap.Garden.cs`) — painted, A620.
30. ✅ Goods piled on the ground (`VillageMap.Piles.cs`, `VillageMap.GoodsThings.cs`): all fifty-four, and the worn earth under a heap — painted, A631.
31. ⚪ Tiny square for a pile too small to draw.
32. ✅ Handcarts parked at doors, piled in stores, new in the carpenter's yard (`VillageMap.HomeThings.cs Handcart`) — painted, A620. One being pushed is the villagers' (§17.1: 1).
33. ✅ The goods in the founders' cart (`Yards.cs Wagon`) — painted, A631; its flat bars are drawn only with the watercolour off. The cart itself is B6's.
34. ✅ Tobin's wagon and its loads, every side (`VillageMap.TeamPainted.cs`, `VillageMap.TeamViews.cs`) — painted, A567, A570.
35. ⏳ The disc of water in a trough, a butt or a tub (`Yards.cs`) — *new, A619.* Small. B5

### 17.6 Map: effects and weather
1. ⏳ Chimney smoke (`VillageMap.Smoke.cs`, a generated image). Small. B9
2. ⏳ The brewery's steam and the tavern pot's. Small. B9
3. ⏳ Smoke from a fire. Small. B9
4. ⏳ Night glow pools; bonfire and fire light (`Night.cs`, `Bonfire.cs`, `Fire.cs`). Small. B9
5. ⏳ Lit window slits; the tavern's light fans. Small. B9
6. ⏳ Straw and sprig at a sick home (`SickMark.cs`). Small. B9
7. ⏳ Chapel bell rings. Small. B9
8. ⏳ Water rings from ducks. Small. B9
9. ⏳ Snow over burnt char. Small. B9
10. ⏳ Falling snowflakes (shader `snowfall.gdshader`). Medium. B9
11. 🖌️ The minstrel's notes. Painted: the notes. Drawn: the pale discs behind them. Small. B9

### 17.7 Map: overlays
- ⏳ The sick-bed picture over a house (`Sickroom.cs`). B9
- ⏳ Shadow discs under the sick face and remedy icons. B9
- 🖌️ The greeting and song bubble (`Greeting.cs`, `Customs.cs`). Painted: the picture in it. Drawn: the bubble. B9
- 🖌️ The heap tag (`HeapTags.cs`). Painted: the good's icon. Drawn: paper, string, knot. B9
- ⚪ Stay drawn: the selected outline, route lines, gathering rings, idle and full rings, the well's reach, the wells' and bees' reach
  drops, the placement ghost, the market's served homes, the brush ghost, zone borders and washes, sites seen through the canopy, the
  grid and wear overlay, and contour lines.

### 17.8 HUD: icons
1. ✅ Holding pen icon and its owed version — painted, A564.
2. ✅ Holding pen build card — painted, A564.
3. ✅ Villager, child and elder chips in the top bar (`Main.cs WorldChip`). **Painted, A643.**
4. ✅ Working/stopped light on cards (`Main.Cards.cs Light`): `light.png` and `light-stopped.png` are painted and nothing loads them. **Painted, A643.**
5. ✅ Gold "owed" dot on build cards (`Main.BuildCards.cs`). **Painted, A643.**
6. ✅ Ink ring round a founder's trade icon (`RecordsCharts.cs RecordsMedallion`). **Painted, A643.**
7. ✅ Silhouettes for things not met yet (`RecordsSilhouette`). **Painted, A643.**
8. ✅ Standing marks: seal, half ring, cross, dash (`RecordsStandingMark`). **Painted, A643.**
9. ✅ A figure for every soul since the founders (`RecordsEveryoneSince`). **Painted, A643.**
10. ✅ Pen flourish under a founder's dates (`RecordsFlourish`). **Painted, A643.**
11. ✅ Tech tree ticks, rings, brackets (`TechTreeView.cs`). **Painted, A643.**
12. ✅ The windows' ✕, grip, − and +, and the fold arrow, typed as letters: `close`, `grip`, `minus`, `plus` and `fold` are painted in `textures/ui/controls/` and nothing loads them — *new, A619.* **Painted, A643.**

### 17.9 HUD: chrome and glyphs
- ✅ The text field and dropdown box, (`OakLook.Base.cs`; the oak the only look, A628). **Painted, A643.**
- ✅ The slider groove and grabber. **Painted, A643.**
- ✅ The pen frame round *Found a new village* (`PenFrame.cs`). **Painted, A643.**
- ✅ The rule under the title (`TitleScreen.cs`). **Painted, A643.**
- ✅ The Records plates and their hairlines (`Main.RecordsWindow.cs Plate`). **Painted, A643.**
- ✅ The new-game backdrop and veil (`NewGameScreen.cs`). **Painted, A643.**
- ✅ The oak pause button's two bars (`Main.OakBoards.cs PauseAsBars`) — *new, A619.* **Painted, A643.**
- ⚪ Stay drawn: the hover wash, the list selection wash, the pause dimming; the oak look's solid squares, at Joe's *"leave solid squares for now"* (A607).

### 17.10 HUD: charts
- ✅ The shelf share bars (`bar-track.png` and `bar-fill.png` are painted; the shelf does not use them). **Painted, A643.**
- ✅ The tech tree's progress bars, Godot's plain grey — *new, A619.* **Painted, A643.**
- ~~⏳ The minimap ground and building dots (`Minimap.cs`).~~ ⛔ Off the register: the minimap removed at Joe's word (D1379, 2026-12-23: *"remove 'the valley' mini map function from the game and from the menu"*).
- 🖌️ The building picture on cards (`BuildingPortrait.cs`). Painted: the building, as the map draws it. A site and the paper behind it are painted since A643. Drawn: a bridge, the fountain, the Shining Rock and a holding pen, as a plain shape. B4
- ⚪ Stay drawn: the Records line charts and bars, the tech-tree and family-tree lines, the founding ring, the log wash.

### 17.11 A442's list, as it stood (superseded at A563, kept so nothing it knew is lost)


Read off the view's code at `5d485809` (every *"stand-in"* and *"placeholder"* note in `src/Kith.Game`, checked against
what the game draws). Not a to-do list: each is the art lane's when Joe queues it.

| Thing | What draws it (until A442 for the first two) | Note |
|---|---|---|
| **The hunted animal's carcass** (D1004) | A dark disc `#5a2a22` in the tile's corner (`VillageMap.DrawCarcasses`) | ⛔ **this row was wrong** — the carcass loads no painting, it is all code (A563, the coordinator's audit; §17.2 row 10) · ✅ **painted, A442 (Joe's K1):** the deer where it fell, rotting by the sim's days — crows, bones, a fade (`VillageMap.Carcass.cs`); the disc is the watercolour-off look |
| **The store crates** (D419) | A coloured bar per good over the roof, as tall as its share (`VillageMap.CratesIn`) — granary, warehouse, market, trading post, barn | ✅ **painted, A442 (Joe's S1):** each good as itself in the yard (A159's piles, the six biggest), a market's in its aisle, a stall's on its counter, a barn's yard as it was (`VillageMap.StoreGoods.cs`); the bars are the watercolour-off look |
| The Records window (W13) | Stand-in inks (`Main.RecordsWindow.cs`, `town-hall.md §12.10`) | Joe: *"i dont love the design, but we can visit that later"* (D1125) · 🎨 **redesigned, A450** (`records-window-art.md`): cards, a grid, the standing's marks, headline figures — still drawn in code (`RecordsCharts.cs`) in `UiLook`'s inks, nothing painted asked |
| The school | A shingle roof with a chimney and no yard — the one workplace without a yard row (`VillageMap.Roofs.cs`) | ✅ **its yard, A445 (Joe's S1):** the playground — hopscotch, a hoop and stick, a ball, the bell, the stove's wood by level (`VillageMap.School.cs`, `building-yards.md §3.5`) |
| The sick in the infirmary | ~~Their face drawn over the roof, not the patient's home (`VillageMap.SickMark.cs`)~~ — ⛔ **this row was wrong at A442** (A445): with the buildings painted the ward's roof comes off over its beds (A364, A367); the face is only the unpainted look. It was copied from a stale comment | ✅ **A445 (Joe's I0):** the stale comment corrected; and a bed at the infirmary made a roof, so a patient with no home in one (and the herbalist tending them) is no longer drawn standing at its door (`infirmary-art.md §7`) |
| Tobin's track | The village's own painted path from the day his wheels pass (D1108) | Joe kept it (T1, A433); R2's ruts are the alternative |
| Fishing boats | ⬜ nothing — not in the sim | §8 |
| ~~The minimap~~ | ~~Flat marks, three kinds (§14 item 4)~~ | ⛔ removed at Joe's word (D1379, 2026-12-23: *"remove 'the valley' mini map function from the game and from the menu"*) |
| Overlays | Rings (the full store's and the stopped building's are painted badges since A640, `awaiting-paint.md §7`), the fire's seal, the well's coverage, the brush's ghosts (§9) | Probably stay drawn |

**Stale *"stand-in until the art lane's"* notes, for whoever next touches each file** (the art is in; the note is not true
with the watercolour on, and is with it off): the fountain's row in `VillageMap.Roofs.cs` (painted A436), W8's three moments
in `MomentGlyph.cs` (faces painted A373, A380, A385 — the glyph is the no-file fallback), the market stall in
`BuildingGlyph.cs` (painted A429), the dead under a cloth in `VillageMap.Cemetery.cs` (A287), the Shining Rock's fleck colour
in `VillageMap.cs` (painted A439). Ale's in `GoodsPalette.cs` is corrected at A442 (its colour was Joe's at A183).

# 7B's pictures — the chapel, the church, the priest and their icons (A492)

> **Status: ✍️ MOCKED (A492, 2026-12-15) — ⏸️ JOE'S PICK; nothing built.** Art lane (CLAUDE.md *Two tracks*), branch `art`.
> The request is `faith-chapel.md §8` (D1231–D1234), cut into HANDOFF's ⏸️ list at D1234. Started at Joe's *"Start both"*
> (typed in the coordinator's session, to *"Start the chapel's pictures and 7C, orchards and bees, together?"*) — the go-ahead
> to start, not a look. Mocks outside git: `D:/Projects/brushes/chapel/` (`chapel_looks.jpg` the sheet; `game/` a scratch copy
> of `art` at `a62e180d`; `patch.py` the temporary hook; `render.gd` and `run.sh` the windowed render; `icons/` and `card/`
> the Photoshop scripts and their PNGs).

## 1. What is there today, read off the code (`a62e180d`)

- **The chapel** is a priest workplace drawn as any workplace: `RoofOf(JobKind.Priest)` → a plain thatched roof
  (`VillageMap.Roofs.cs`), multiplied by the trade colour `#3b3548` — so it reads as a near-black house. The church is the
  same in slate (`ChurchLook`, `VillageMap.Infirmary.cs`, chosen by `SimWorld.IsAChurch`). Neither has a bell-cote, tower,
  porch or any shape of its own; at play zoom both read as houses.
- **Worn and ruined** come free with every workplace: the roof colour is weathered by `Condition`, a ruin is drawn fallen-in
  with dashed eaves. The chapel wears 8/12/20 years and burns; the church 16/24/40 and never burns.
- **A church rebuilt over a standing chapel** is a construction site with `RebuildsChapel` on the chapel's own ground: today
  the generic site wash (0.18 alpha, a progress band, an outline) over the painted chapel. When the church is raised, the
  roof cache's A388 fade carries the chapel's look into the church's.
- **The priest** is `new(Rgb.Hex("#3b3548"), Head.Bare, Tool.None, Length.Ankle)` in `PersonPainter.LookOf`. Three things
  break *"a long dark robe, bare head"*: `Pigment` floors the value at 0.5 and saturates, so the robe paints **violet**; a
  bare head is randomised for everyone (about one in five gets a coif, one in eight a red cap); half of everyone gets
  sleeves in a random colour. Seen: `chapel_looks.jpg` §4, the top row.
- **Icons:** `buildings/chapel`, `buildings/church` and `trades/priest` are on the probe's `ArtAwaited`
  (`Main.UiIconsProbe.cs`); their rows show a glyph. No build card: the card falls back to a wash.
- **The trade colour `#3b3548`** is ΔE 22.9 from its nearest trade (the fisher) and 23.0 from the farmer, L\* 23.5 — the
  groundskeeper was accepted at 22, so it can stay.

## 2. The looks mocked (windowed, `--screen 1`, on a copy of his Ashbourne `larch-heath-28` autosave-1, Summer Y75)

A chapel, a church and a second chapel with a church's rebuild begun over it, raised through the sim beside his farm.

- **The chapel (recommended):** a timber nave in **shingle**, its ridge along the long side, a **lower chancel** stepped off
  one end (the plan that says *church* at a glance, where a bell-cote alone read as a chimney), a **porch** at the door on
  the long side with a step, a **bell-cote** at the west gable with a finial and a long shadow. Ruined: the bell-cote a dark
  stump.
- **The church (recommended):** the same ground, the nave and chancel in **slate**, a **stone tower** at the west end with a
  **spire** and a long swept shadow. Ruined: the tower an open dark well, the spire gone.
- **Roof colour (recommended):** their own — oak shingle `#7d6a58` and slate `#77757a`, each a quarter of the way to the
  priest's colour; the trade colour stays on the glyph, the face and the card.
- **Alternatives:** (a) the roofs in the trade colour as today — near-black, the shapes lost; (b) the chapel **thatched**;
  (c) the tower **battlemented**, no spire.
- **The priest:** **P1 (recommended)** an unpainted dark robe `#4b4060`, sleeves in the robe, always bare-headed, a pale
  stole down the front; **P2** the same with a short pale cape; **P3** today's violet with the stole.
- **Icons and cards** (Photoshop, the woodcut look on the 256 grid, as the school's and the infirmary's): the chapel
  timber-framed with a bell-cote and bronze bell, the church stone with a spire; their owed versions with the gold medallion;
  the priest's trade icon a hand bell. Build cards for both, 264×336.

## 3. Joe's calls

1. The chapel's roof — **shingle** or thatch.
2. The church's tower — **spire** or battlemented.
3. The roofs' colour — **their own, a quarter toward the priest's**; about half toward it; or the trade colour as today.
4. The priest — **P1**, P2 or P3.
5. The trade colour `#3b3548` — **kept** on the glyph and map.
6. The rebuild — **the site wash as today** (no change; the site is the systems lane's draw).
7. The icons and cards as drawn.
8. **His OK for files outside the art table:** `VillageMap.Roofs.cs` (two `RoofForm` values, `RoofOf(Priest)`, the
   drawing's case, a `ridge` argument on `RoofFaces`, the probe's call), `VillageMap.Infirmary.cs` (`ChurchLook`), two new
   files `VillageMap.Chapel.cs` and `VillageMap.ChapelProbe.cs`, `PersonPainter.cs` (the priest's robe, sleeves, bare head
   and stole), `Main.UiIconsProbe.cs` (three names off `ArtAwaited`); `TradeGlyph.cs` only if the colour changes.

## 4. The build, once picked

- `VillageMap.Chapel.cs`: the nave, chancel, porch, bell-cote and tower drawn into the roof cache (laid once a look, never a
  frame); `RoofForm.Chapel` and `RoofForm.Church`.
- `PersonPainter`: the priest special-cased — the robe unpainted, the sleeves the robe, the head always bare, the stole.
- `textures/ui/icons/{buildings,trades}/` and `textures/ui/cards/`: imported with mipmaps (A354); the three names off
  `ArtAwaited`.
- **Probe** `chapel art:` in `ThePaintedBuildingsHold` — the chapel's and the church's looks are their own forms, the
  bell-cote and the tower inside the building's footprint plus shadow, the ruin without bell or spire, the priest's robe dark
  and unpainted and his head bare; every guard red-checked, its reds counted (D326).
- **Seen** windowed on a copy of his save before it goes back to him.

# The data file's notes on the keys that moved into rows (7A, D1228)

When 7A wrote the goods, the buildings and the batch trades into `data/sim.config.json` as rows (`specs/rows-into-data.md`
§4.2, Joe's call 1: *"Yes to both"*), the keys that had priced those rows left the file, and the comments that stood
over them went with them. They are kept here **verbatim**, each under the line range it held in the file at `5cccd4fe`,
because they are the reasoning behind the numbers the rows now state — the §7 entries they cite are the fuller account.
Where a paragraph also held keys that stayed, only the departing lines are here and the paragraph is still in the file.

⚠️ This is a record, not a to-do list. A number changes in its row, not here.

## Lines 340–343: `gravel_road_stone_per_tile`, `gravel_road_work_ticks_per_tile`, `cobbled_road_stone_per_tile`, `cobbled_road_work_ticks_per_tile`

```jsonc
  "gravel_road_stone_per_tile": 2,
  "gravel_road_work_ticks_per_tile": 4,
  "cobbled_road_stone_per_tile": 5,
  "cobbled_road_work_ticks_per_tile": 8,
```

## Lines 624–624: `forester_hut_capacity`

```jsonc
  "forester_hut_capacity": 2,
```

## Lines 630–630: `logs_per_house`

```jsonc
  "logs_per_house": 30,
```

## Lines 696–698: `gatherer_hut_capacity`

```jsonc
  // How many work one forager's hut: THREE (Joe, D603: "each forager hut
  // should have a max of 3 workers"; two since D262).
  "gatherer_hut_capacity": 3,
```

## Lines 700–704: `gatherer_hut_logs`, `gatherer_hut_work_ticks`

```jsonc
  // What it costs. A real price, unlike the pile and the builder's hut
  // -- neither of those can be charged, because nothing can be built
  // without them, and a gatherer's hut has no such circle to break.
  "gatherer_hut_logs": 25,
  "gatherer_hut_work_ticks": 40,
```

## Lines 706–717: `forester_hut_logs`, `forester_hut_work_ticks`

```jsonc
  // ---- The forester's hut (forests-and-gathering.md) ---------
  // A wood somebody KEEPS, rather than one they only ever take from.
  // It fells the ground the player paints for it -- so timber has a
  // location and a quantity, and the gap you made is on the map -- and
  // with the mode switched it PUTS TREES BACK, which is the only thing
  // in this game that makes the valley richer than it found it.
  //
  // That is what makes over-clearing recoverable rather than terminal,
  // which is why it ships before the thickets retire: after that, a
  // felled ring is a village with no food.
  "forester_hut_logs": 25,
  "forester_hut_work_ticks": 40,
```

## Lines 732–742: `farmhouse_logs`, `farmhouse_work_ticks`

```jsonc
  // ---- The farm (crops-and-orchards.md, D161) ----------------
  // A farm is a forester's hut with a different verb: a workplace
  // whose extent is painted work ground, sown in spring and reaped
  // in autumn. The year becomes something you watch happen instead
  // of a number that changes.
  //
  // What it costs. Priced like its siblings and deliberately not
  // free -- the pile and the builder's hut are free because nothing
  // can be built without them, and a farm has no such circle.
  "farmhouse_logs": 25,
  "farmhouse_work_ticks": 40,
```

## Lines 784–801: `farmhouse_seats`

```jsonc
  // How much of its own harvest a farm holds before the walk gets
  // longer (Joe: 100).
  //
  // It is the first Workplace.Store in the project's history that
  // anything writes to -- professions.md 4's fifth element, on the
  // type since D30 and dead ever since. A buffer, not a
  // destination: the granary is still where food lives, and the 100
  // means something because the farmer hauls to the nearest storage
  // WITH ROOM, so the store underfoot fills first.
  // How many people fit in a farmhouse. CONTENT, not a
  // derivation, and it used to be the other way round: deriving it
  // from max_household_size / MouthsFedByOneAdult gave 1, which is
  // arithmetically fine and a bad building — a workplace with one
  // seat reads as broken rather than as small. How many pairs of
  // hands fit in a steading is a fact about the world; what they
  // produce is what gets derived.
  // THREE (Joe, D603: "each farmhouse should have a max of 3 workers").
  "farmhouse_seats": 3,
```

## Lines 803–803: `farm_store_cap`

```jsonc
  "farm_store_cap": 100,
```

## Lines 805–821: `home_store_cap`

```jsonc
  // ---- The house's larder (D399) -----------------------------
  // A LARDER HAS WALLS (Joe, 2026-09-20). It was the one store in the
  // game with none. Food and firewood together; the hearth's share is
  // reserved first and the household's food target is clamped to what
  // is left (SimWorld.TargetFoodFor), so a family bigger than their
  // house keeps less of a winter at home and walks to the granary more.
  //
  // 400 BITES, WHICH IS THE POINT: at stockpile_target 95 a four-member
  // household wants 380 food and the winter's firewood is 24, so any
  // household of four or more is capped. MEASURED over twelve shipped
  // seeds x fifty years, against the same arm uncapped: alive 109 -> 122,
  // peak 161 -> 159, starved 36 -> 30, food on the ground 36,548 ->
  // 35,827. Across 200/300/400/500/uncapped the spread is seed noise,
  // so this is the largest number that still bites rather than a cliff
  // anybody measured a village against. It is the house TIERS' hook
  // (D206): a stone cottage raises it by changing a row.
  "home_store_cap": 400,
```

## Lines 823–849: `cottage_logs`, `cottage_stone`, `cottage_work_ticks`, `cottage_store_cap`, `cottage_winter_firewood`, `cottage_exposure_days_sheltered`, `manor_logs`, `manor_stone`, `manor_work_ticks`, `manor_store_cap`, `manor_winter_firewood`, `manor_exposure_days_sheltered`, `stone_house_lasts_percent`

```jsonc
  // ---- House tiers (D716-D719, specs/house-tiers.md) ----------
  // Wooden Cabin -> Stone Cottage -> Insulated Manor on the firewood axis
  // (D206, Joe's ladder). Three dwelling rows, one mechanism: every house
  // stands on the cabin's 2x1 ground and holds 5 (Joe, D718: "keep it at
  // 5"). The CABIN's winter is not here: it is the two keys it always was
  // (ceil(days_per_season / firewood_burn_interval_days) x
  // firewood_per_winter_day = 24), so a village of cabins burns, and
  // hashes, exactly as before. A house burns its winter evenly over the
  // beats, so any number below is reachable (D189's grid is gone).
  //
  // EVERY NUMBER IS A PROPOSAL until the spec's arm B is filled on the
  // harness: the stone prices and work, the larders (Joe: each tier
  // bigger than the last), the fireless days ("keeps its warmth") and
  // how long stone lasts ("lasts", 200 = twice the cabin's 8/12/20 years).
  "cottage_logs": 20,
  "cottage_stone": 30,
  "cottage_work_ticks": 45,
  "cottage_store_cap": 600,
  "cottage_winter_firewood": 12,
  "cottage_exposure_days_sheltered": 30,
  "manor_logs": 30,
  "manor_stone": 45,
  "manor_work_ticks": 60,
  "manor_store_cap": 800,
  "manor_winter_firewood": 5,
  "manor_exposure_days_sheltered": 40,
  "stone_house_lasts_percent": 200,
```

## Lines 894–900: `builder_hut_seats`

```jsonc
  // How many hands one builder's hut holds. Joe, 2026-08-30: "One builder's hut should
  // have 3 employees only. If the user wants more builders, they can build a new builder's
  // hut." This was DERIVED until then (every hand a 20-household village could spare once
  // it had fed and heated itself, which came to 21) and is now stated, like every other
  // workplace except the forester's hut. NOTE: a builder's hut is free and instant, so
  // "build another" is a click rather than a decision -- see BuilderHutSeats.
  "builder_hut_seats": 3,
```

## Lines 949–949: `woodcutter_hut_capacity`

```jsonc
  "woodcutter_hut_capacity": 2,
```

## Lines 965–994: `tool_uses`, `tool_speed_bonus_percent`, `tool_yield_bonus_percent`

```jsonc
  // ---------------------------------------------------------------
  //  Tools, and the smith who makes them (D391, specs/tools-and-the-smith.md)
  // ---------------------------------------------------------------
  //
  // A tool hangs off the villager, wears one use per work action (a gather,
  // a fell, a split, a cast, a hunt, a tile sown or reaped), and quickens the
  // action it begins (D429). A worker WITHOUT one works at today's number to the
  // unit -- the survival floor never counts a tool (D353) -- so the founders'
  // cart_tools are a gift that fades, never a break year.
  //
  // tool_uses: MEASURED, not typed -- see the spec's section 6 for the run.
  // Kept at 150 under ticks by Joe's call (D429), though a quicker action wears
  // a tool sooner: "there will be different tool types later with different
  // durabilities (stone v iron for example)".
  // tool_speed_bonus_percent: on TICKS, Joe's call (D395). 34 is where a
  // three-tick gather gets a whole tick (3 -> 2; 4 -> 3, 10 -> 7, 15 -> 10).
  // Multiplied with mastery and rounded once: a master's 3 -> 1, 4 -> 2.
  // tool_yield_bonus_percent: 25, KEPT BESIDE THE TICKS (Joe, D429). Ticks
  // alone was measured: a forager's trip is one gather between two walks, so
  // 3 -> 2 ticks saves one tick in about fifteen -- 55 fifty-year villages read
  // 380 alive against 440 on yield alone and 321 with no tools. Both: 444.
  //
  // THESE THREE PRICE THE STONE TOOL since iron tools came (D446; Joe:
  // "stone = today's, iron stronger"). A tool's numbers are columns on its
  // good's row, and the built-in rows read these keys -- so the founders' stone
  // tools are today's tool to the unit, and a village with only stone tools
  // plays and hashes exactly as before.
  "tool_uses": 150,
  "tool_speed_bonus_percent": 34,
  "tool_yield_bonus_percent": 25,
```

## Lines 999–999: `coat_winters`

```jsonc
  "coat_winters": 3,
```

## Lines 1004–1011: `iron_tool_uses`, `iron_tool_speed_bonus_percent`, `iron_tool_yield_bonus_percent`

```jsonc
  // THE IRON TOOL (tools-and-the-smith.md 9.2, Joe's order of magnitude, D434):
  // lasts 250 uses, takes half off an action's ticks (a gather still 3 -> 2, a
  // split 4 -> 2, a cast 10 -> 5, a hunt 15 -> 8) and brings in 35% more.
  // Measured as an upper bound before it was built (every tool in the valley at
  // these numbers): 504 alive over D420's 55 villages against 444.
  "iron_tool_uses": 250,
  "iron_tool_speed_bonus_percent": 50,
  "iron_tool_yield_bonus_percent": 35,
```

## Lines 1018–1029: `smithy_logs`, `smithy_stone`, `smithy_work_ticks`, `smithy_capacity`, `iron_per_tool`, `firewood_per_tool`, `stone_per_stone_tool`, `logs_per_stone_tool`

```jsonc
  "smithy_logs": 25,
  "smithy_stone": 36,
  "smithy_work_ticks": 40,
  "smithy_capacity": 2,
  "iron_per_tool": 4,
  "firewood_per_tool": 4,
  "stone_per_stone_tool": 2,
  "logs_per_stone_tool": 1,
```

## Lines 1049–1091: `bread_nutrition`, `wheat_per_grind`, `flour_per_grind`, `grind_ticks`, `grinds_per_stint`, `flour_per_bake`, `bread_per_bake`, `bake_ticks`, `bakes_per_stint`, `firewood_per_firing`, `mill_logs`, `mill_stone`, `mill_work_ticks`, `mill_capacity`, `bakery_logs`, `bakery_stone`, `bakery_work_ticks`, `bakery_capacity`

```jsonc
  "bread_nutrition": 2,
  "wheat_per_grind": 20,
  "flour_per_grind": 20,
  "grind_ticks": 4,
  "grinds_per_stint": 4,
  "flour_per_bake": 20,
  "bread_per_bake": 20,
  "bake_ticks": 4,
  "bakes_per_stint": 4,
  "firewood_per_firing": 1,
  "mill_logs": 30,
  "mill_stone": 24,
  "mill_work_ticks": 40,
  "mill_capacity": 2,
  "bakery_logs": 25,
  "bakery_stone": 24,
  "bakery_work_ticks": 40,
  "bakery_capacity": 2,
```

## Lines 1101–1123: `barley_per_brew`, `ale_per_brew`, `brew_ticks`, `brews_per_stint`, `brewery_logs`, `brewery_stone`, `brewery_work_ticks`, `brewery_capacity`, `tavern_logs`, `tavern_stone`, `tavern_work_ticks`, `tavern_capacity`, `cemetery_small_logs`, `cemetery_small_stone`, `cemetery_small_work_ticks`, `cemetery_medium_logs`, `cemetery_medium_stone`, `cemetery_medium_work_ticks`, `cemetery_large_logs`, `cemetery_large_stone`, `cemetery_large_work_ticks`

```jsonc
  "barley_per_brew": 20,
  "ale_per_brew": 10,
  "brew_ticks": 4,
  "brews_per_stint": 4,
  "brewery_logs": 25,
  "brewery_stone": 12,
  "brewery_work_ticks": 40,
  "brewery_capacity": 2,
  "tavern_logs": 30,
  "tavern_stone": 12,
  "tavern_work_ticks": 40,
  "tavern_capacity": 1,
  "cemetery_small_logs": 10,
  "cemetery_small_stone": 5,
  "cemetery_small_work_ticks": 20,
  "cemetery_medium_logs": 20,
  "cemetery_medium_stone": 10,
  "cemetery_medium_work_ticks": 40,
  "cemetery_large_logs": 30,
  "cemetery_large_stone": 20,
  "cemetery_large_work_ticks": 60,
```

## Lines 1187–1201: `leather_per_coat`, `sew_ticks`, `sews_per_stint`, `tailor_shop_capacity`, `wool_per_coat`

```jsonc
  "leather_per_coat": 2,
  "sew_ticks": 10,
  "sews_per_stint": 2,
  "tailor_shop_capacity": 2,
  "wool_per_coat": 3,
```

## Lines 1212–1230: `workshop_logs`, `workshop_stone`, `workshop_work_ticks`, `workshop_capacity`, `logs_per_handcart`, `make_ticks`, `makes_per_stint`

```jsonc
  "workshop_logs": 25,
  "workshop_stone": 12,
  "workshop_work_ticks": 40,
  "workshop_capacity": 2,
  "logs_per_handcart": 10,
  "make_ticks": 20,
  "makes_per_stint": 1,
```

## Lines 1240–1243: `school_logs`, `school_stone`, `school_work_ticks`, `school_capacity`

```jsonc
  "school_logs": 30,
  "school_stone": 12,
  "school_work_ticks": 40,
  "school_capacity": 2,
```

## Lines 1336–1387: `barn_logs`, `barn_work_ticks`, `barn_capacity`, `barn_store_cap`, `trading_post_logs`, `trading_post_stone`, `trading_post_work_ticks`, `trading_post_capacity`, `trading_post_store_capacity`, `pasture_fence_logs_per_edge`, `pasture_fence_work_ticks_per_edge`

```jsonc
  "barn_logs": 40,
  "barn_work_ticks": 40,
  "barn_capacity": 2,
  "barn_store_cap": 2700,
  "trading_post_logs": 30,
  "trading_post_stone": 24,
  "trading_post_work_ticks": 40,
  "trading_post_capacity": 1,
  "trading_post_store_capacity": 800,
  "pasture_fence_logs_per_edge": 1,
  "pasture_fence_work_ticks_per_edge": 2,
```

## Lines 1402–1409: `quarry_logs`, `quarry_stone`, `quarry_work_ticks`, `quarry_capacity`, `quarry_dig_ticks`, `stone_per_dig`, `digs_per_stint`

```jsonc
  "quarry_logs": 25,
  "quarry_stone": 0,
  "quarry_work_ticks": 40,
  "quarry_capacity": 2,
  "quarry_dig_ticks": 4,
  "stone_per_dig": 10,
  "digs_per_stint": 4,
```

## Lines 1411–1418: `face_reach_tiles`

```jsonc
  // A QUARRY OR A MINE STANDS NEAR ITS SEAM (Joe, D539/D540: "same way fishing
  // hut is for water", "4 tiles"; then D541: "update from 4 tiles distance to 2
  // tiles. i want it even closer."; specs/seam-reach.md). Within this many tiles
  // (|dx| + |dy|) of rock or iron the village can walk to, or it cannot be
  // placed; and its faces may be painted only this near it. Measured first: in
  // 64 shipped valleys every one of 555 stone and 172 iron reachable seams
  // keeps a legal site even at 1, so no number here strands a seam. 0 = off.
  "face_reach_tiles": 2,
```

## Lines 1431–1438: `mine_logs`, `mine_stone`, `mine_work_ticks`, `mine_capacity`, `mine_dig_ticks`, `iron_per_dig`, `mine_digs_per_stint`

```jsonc
  "mine_logs": 30,
  "mine_stone": 15,
  "mine_work_ticks": 40,
  "mine_capacity": 2,
  "mine_dig_ticks": 6,
  "iron_per_dig": 5,
  "mine_digs_per_stint": 8,
```

## Lines 1451–1453: `well_logs`, `well_stone`, `well_work_ticks`

```jsonc
  "well_logs": 10,
  "well_stone": 15,
  "well_work_ticks": 20,
```

## Lines 1473–1492: `bridge_logs_per_tile`, `bridge_work_ticks_per_tile`, `stone_bridge_stone_per_tile`, `stone_bridge_logs_per_tile`, `stone_bridge_work_ticks_per_tile`, `bridge_wood_tile_cost`, `bridge_stone_tile_cost`

```jsonc
  "bridge_logs_per_tile": 8,
  "bridge_work_ticks_per_tile": 10,
  "stone_bridge_stone_per_tile": 12,
  "stone_bridge_logs_per_tile": 4,
  "stone_bridge_work_ticks_per_tile": 15,
  "bridge_wood_tile_cost": 10,
  "bridge_stone_tile_cost": 8,
```

## Lines 1515–1517: `building_wears_in_years`, `building_fails_in_years`, `building_ruined_in_years`

```jsonc
  "building_wears_in_years": 8,
  "building_fails_in_years": 12,
  "building_ruined_in_years": 20,
```

## Lines 1900–1981: `herbalists_hut_logs`, `herbalists_hut_stone`, `herbalists_hut_work_ticks`, `herbalists_hut_capacity`, `herbs_per_remedy`, `remedy_make_ticks`, `remedies_per_stint`, `infirmary_logs`, `infirmary_stone`, `infirmary_work_ticks`, `infirmary_capacity`

```jsonc
  "herbalists_hut_logs": 20,
  "herbalists_hut_stone": 5,
  "herbalists_hut_work_ticks": 30,
  "herbalists_hut_capacity": 1,
  "herbs_per_remedy": 2,
  "remedy_make_ticks": 4,
  "remedies_per_stint": 4,
  "infirmary_logs": 30,
  "infirmary_stone": 12,
  "infirmary_work_ticks": 40,
  "infirmary_capacity": 1,
```

## Lines 2046–2077: `granary_capacity`

```jsonc
  // HOW BIG THE VILLAGE CAN GET, stated as a fact about a building (D33).
  //
  // A granary holds a winter's store for this many people; VillageEconomy
  // derives the quantity from it, and derives the population ceiling from
  // that. Births are gated on the granary holding a share of what everyone
  // alive would want, so once the village outgrows what the building can
  // hold, it stops growing. That is the whole mechanism, and it is what
  // makes the population hold a flat line instead of overshooting and
  // falling back: measured over 200 years, 24-35 people here against
  // 24-86 with the cap removed.
  //
  // A number about the BUILDING, like how many hands fit at a berry patch -
  // which is why it is here rather than derived. What is NOT typed in is the
  // consequence: the player answers a ceiling they have hit by building a
  // second granary (D33, D43), which prices the buffer rather than capping
  // it (D39). This line is the price per granary, not the village's limit.
  // ⭐⭐ A SIZE, NOT A PROMISE (D219, Joe): "it's fine if the granary feeds a
  // different number of people. The user should build more granaries -- and will
  // need to! -- and upgrade them."
  //
  // Was `granary_feeds_people: 30`, multiplied by a winter's ration to reach a
  // quantity. The trouble with that: a village that ate more got a BIGGER granary
  // for free, because the building resized itself to keep its promise. A granary is
  // a box. How many people it feeds is a consequence of how much they eat, so a
  // village that eats more now needs MORE GRANARIES -- which is D39's "the buffer is
  // priced, not capped" applied to the building, and what gives an upgrade tier
  // something to be.
  //
  // 2500 is a round number Joe chose, sitting between what the shipped config used
  // to derive (2310) and what the test fixture derived (2850) -- see D219 for why
  // those two ever differed, which is a food drift this change made visible.
  "granary_capacity": 2500,
```

## Lines 2079–2083: `library_shelves`

```jsonc
  // ---- The library (tech-tree.md) -------------------------------
  // Shelves in a library, 3 -> 5 (D389, Joe playing). Four techniques exist
  // today, so a library holds them all; the shelf is a decision again the day
  // the tree passes five (SimConfig.LibraryShelves).
  "library_shelves": 5,
```

## Lines 2094–2100: `market_capacity`

```jsonc
  // More than one trader - a market is a place several people work.
  // ZERO SWITCHES IT OFF, and that is a supported state with a test
  // on it: households still fetch for themselves, so an unstaffed
  // market means longer walks and stranded goods, never a family
  // that cannot eat. The moment that stops being true, the market
  // has become the cliff fetching was designed to avoid.
  "market_capacity": 2,
```

## Lines 2110–2114: `market_store_capacity`

```jsonc
  // What the market HOLDS, food and firewood together (D416, Joe: "increase
  // market capacity to 4000"; D612: "from 4000 to 8000"). Stated, like the
  // granary (D219). Its goods' limits are its split: they may not add up past
  // it, and at a market they replace the half-for-food rule (D361, Joe's call).
  "market_store_capacity": 8000,
```

## Lines 2123–2124: `market_stall_capacity`, `market_stall_store_capacity`

```jsonc
  "market_stall_capacity": 1,
  "market_stall_store_capacity": 4000,
```

## Lines 2138–2159: `granary_logs`, `granary_work_ticks`, `warehouse_logs`, `warehouse_work_ticks`, `market_logs`, `market_work_ticks`, `hut_logs`, `hut_work_ticks`

```jsonc
  // ---- What buildings cost to raise (D43) --------------------
  // Two numbers each, on purpose. Logs are what the village must
  // HAVE; work ticks are what it must SPEND. A building that is
  // dear in one and cheap in the other is a different decision
  // from one that is dear in both, and a single "cost" would
  // delete that difference.
  //
  // Nothing appears the instant it is paid for: the player marks a
  // site, materials are carried to it, and somebody builds it.
  // That is the same claim D14 makes about distribution and D29
  // about processing - things that happen here are work somebody
  // does. It also means building COMPETES with foraging, so
  // marking six buildings at once is a decision rather than six
  // purchases.
  "granary_logs": 40,
  "granary_work_ticks": 60,
  "warehouse_logs": 30,
  "warehouse_work_ticks": 45,
  "market_logs": 35,
  "market_work_ticks": 50,
  "hut_logs": 25,
  "hut_work_ticks": 40,
```

## Lines 2161–2178: `granary_stone`, `warehouse_stone`, `market_stone`, `market_stall_logs`, `market_stall_stone`, `market_stall_work_ticks`

```jsonc
  // The stone half of a recipe (D213). ONLY THE STORES THE PLAYER MARKS: a
  // granary, a warehouse and a market are durable civic buildings and Joe's own
  // TECH-EXAMPLE prices even a root cellar in wood AND cut stone. The huts and
  // the house pay nothing, and that split was measured rather than chosen --
  // see the block above granary_stone in SimConfig.cs for the fifty-year
  // numbers. A village that never marks a store never needs stone; one that
  // marks a granary it cannot pay for keeps running and is told what it wants.
  // ⛔ STONE PRICES TRIPLED (Joe, D434/D439, `quarry.md §6.3`): a village's core cost ~100
  // stone against ~156 in ONE seam, so hand-clearing covered a whole game and a quarry would
  // have had nothing to do. x3 makes the core ~300 -- two seams by hand -- which is where a
  // quarry earns its keep. Measured over 55 villages (x1/x2/x3: 453/461/454 alive) -- noise.
  "granary_stone": 30,
  "warehouse_stone": 24,
  "market_stone": 30,
  // Half the market, as it is half the market (Joe's call 4, D852).
  "market_stall_logs": 18,
  "market_stall_stone": 15,
  "market_stall_work_ticks": 25,
```

## Lines 2184–2200: `hut_stone`, `woodcutter_hut_stone`, `home_stone`, `gatherer_hut_stone`, `forester_hut_stone`, `farmhouse_stone`

```jsonc
  "hut_stone": 9,
  "woodcutter_hut_stone": 0,
  "home_stone": 6,
  "gatherer_hut_stone": 9,
  "forester_hut_stone": 9,
  "farmhouse_stone": 9,
```

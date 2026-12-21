using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐⭐ Slice 2 of <c>buildings-catalog.md</c> — <b>proving a modder can add a building</b>.
/// </summary>
/// <remarks>
/// <para>
/// The shape <see cref="ModdedGoodTests"/> and <see cref="ModdedJobTests"/> established, on the
/// last of the four enums D168 named: an eleventh building defined in <b>real JSON</b>, parsed by
/// the shipping loader, and driven through the things a building touches. <b>Constructing
/// <see cref="BuildingRow"/> objects in C# would prove the sim can hold eleven buildings; only this
/// proves a modder editing a data file can add one.</b>
/// </para>
/// <para>
/// <b>⛔ NO NEW BUILDING SHIPS INTO THE GAME.</b> The boathouse exists only here. Adding one to the
/// shipped catalogue would be inventing content under cover of an infrastructure slice — and what
/// goes in the catalogue is Joe's content call and Phase 4's business.
/// </para>
/// </remarks>
public sealed class ModdedBuildingTests
{
    private readonly ITestOutputHelper _output;

    public ModdedBuildingTests(ITestOutputHelper output) => _output = output;

    private const int BoathouseId = 10;

    private static BuildingKind Boathouse => (BuildingKind)BoathouseId;

    /// <summary>The modder's own trade — <b>an id the enum has no name for</b>.</summary>
    /// <remarks>
    /// ⚠️ <b>It was 6 until fishing shipped (2026-09-02) and had to move to 7</b>, because
    /// `JobKind.Fisher` now exists and this alias's whole job is to be a trade the enum cannot
    /// name. Renamed with it: two trades called "fisher" in one file is a failure message nobody
    /// can read.
    /// </remarks>
    // ⚠️ 8, not 7 — `JobKind.Hunter` took 7 when hunting shipped.
    // ⚠️ 11 since the miner took 10 (D449); 13 since the miller and the baker took 11 and 12 (D522); 15 since the
    // herdsman and the merchant took 13 and 14 (D590, D591).
    private static JobKind Boatman => (JobKind)30; // 26 until 7H's four took 26–29 (D1255); 24 until the dairy hand and the smoker took 24 and 25 (7G, D1253); 23 until the beekeeper took it (7C, D1236); 22 until the priest took it (7B, D1231); 21 until the herbalist took it (D957); 20 until the groundskeeper took it (D908); 15 until the tailor took it (D661); 16 until the carpenter did (D678); 17 until the teacher (D755); 18 until the brewer and the tavern keeper (D836).

    /// <summary>
    /// A catalogue with an eleventh building and a seventh trade that staffs it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The two lists go together on purpose.</b> A building nobody works at would prove only
    /// half of it; the point of the slice is that <c>works_at</c> can name a building that did not
    /// exist when the sim was written — `jobs-catalog.md §3`'s recorded seam.
    /// </para>
    /// <para>
    /// The built-ins are restated because a <c>buildings</c> array <b>replaces</b> the list rather
    /// than appending to it, and the validator refuses a catalogue missing a built-in id so it
    /// cannot be got half-right.
    /// </para>
    /// <para>
    /// ⚠️ <b>Every recipe here is a literal</b>, where the shipped defaults read their numbers off
    /// the config keys. That is the difference the row exists to make: a modder has no
    /// <c>granary_logs</c> to appeal to, so they state the cost.
    /// </para>
    /// </remarks>
    private static string JsonWithABoathouse => """
    {
      "jobs": [
        { "id": 0, "name": "forager",    "plural": "foragers",    "doing": "gathering",          "works_at": "GathererHut" },
        { "id": 1, "name": "forester",   "plural": "foresters",   "doing": "felling timber",     "works_at": "ForesterHut",   "limited_by": "Logs" },
        { "id": 2, "name": "woodcutter", "plural": "woodcutters", "doing": "splitting firewood", "works_at": "WoodcutterHut", "limited_by": "Firewood" },
        { "id": 3, "name": "marketer",   "plural": "traders",     "doing": "the market",         "works_at": "Market" },
        { "id": 4, "name": "builder",    "plural": "builders",    "doing": "building",           "works_at": "BuilderHut" },
        { "id": 5, "name": "farmer",     "plural": "farmers",     "doing": "farming",            "works_at": "Farmhouse",     "also_works_at": [ "Orchard" ], "limited_by": "Produce" },

        { "id": 6, "name": "fisher",     "plural": "fishers",     "doing": "fishing",            "works_at": "FishingHut",    "limited_by": "Fish" },

        // The modder's own trade, and it staffs the modder's own building — by an id the enum
        // has no name for.
        //
        // ⚠️ IT MOVED 6 → 7 WHEN FISHING SHIPPED (2026-09-02), and the move is the point rather
        // than an inconvenience: this row's whole job is to be an id the enum cannot name, and 6
        // stopped being one the day `JobKind.Fisher` existed. **The example mod was a fisherman;
        // the game grew one.** Renamed too, so two trades called "fisher" cannot be confused for
        // each other in a failure message.
        { "id": 7, "name": "hunter",     "plural": "hunters",     "doing": "hunting",            "works_at": "HunterLodge",   "limited_by": "Meat" },
        { "id": 8, "name": "smith",      "plural": "smiths",      "doing": "forging tools",      "works_at": "Smithy",        "limited_by": "Tools" },
        { "id": 9, "name": "quarrier",   "plural": "quarriers",   "doing": "cutting stone",      "works_at": "Quarry",        "limited_by": "Stone" },
        { "id": 10, "name": "miner",     "plural": "miners",      "doing": "digging iron",       "works_at": "Mine",          "limited_by": "Iron" },
        { "id": 11, "name": "miller",    "plural": "millers",     "doing": "grinding wheat",     "works_at": "Mill",          "limited_by": "Flour" },
        { "id": 12, "name": "baker",     "plural": "bakers",      "doing": "baking bread",       "works_at": "Bakery",        "limited_by": "Bread" },
        { "id": 13, "name": "herdsman",  "plural": "herdsmen",    "doing": "keeping the herd",   "works_at": "Barn",          "limited_by": "Hay" },
        { "id": 14, "name": "merchant",  "plural": "merchants",   "doing": "trading at the post", "works_at": "TradingPost" },
        { "id": 15, "name": "tailor",    "plural": "tailors",     "doing": "sewing coats",       "works_at": "TailorShop",    "limited_by": "Clothing" },
        { "id": 16, "name": "carpenter", "plural": "carpenters",  "doing": "making handcarts",   "works_at": "Workshop",      "limited_by": "Handcart" },
        { "id": 17, "name": "teacher",   "plural": "teachers",    "doing": "teaching",           "works_at": "School" },
        { "id": 18, "name": "brewer",    "plural": "brewers",     "doing": "brewing ale",        "works_at": "Brewery",       "limited_by": "Ale", "uses_tool": true },
        { "id": 19, "name": "tavern keeper", "plural": "tavern keepers", "doing": "keeping the tavern", "works_at": "Tavern" },
        { "id": 20, "name": "groundskeeper", "plural": "groundskeepers", "doing": "keeping the cemetery", "works_at": "CemeterySmall", "also_works_at": [ "CemeteryMedium", "CemeteryLarge" ] },
        { "id": 21, "name": "herbalist", "plural": "herbalists", "doing": "keeping the herbs", "works_at": "HerbalistsHut", "also_works_at": [ "Infirmary" ] },
        { "id": 22, "name": "priest", "plural": "priests", "doing": "leading the services", "works_at": "Chapel", "also_works_at": [ "Church" ] },
        { "id": 23, "name": "beekeeper", "plural": "beekeepers", "doing": "tending the hives", "works_at": "Apiary" },
        { "id": 24, "name": "dairy hand", "plural": "dairy hands", "doing": "making cheese", "works_at": "Creamery", "limited_by": "Cheese", "uses_tool": true },
        { "id": 25, "name": "smoker", "plural": "smokers", "doing": "smoking", "works_at": "Smokehouse", "limited_by": "SmokedFish", "uses_tool": true },
        { "id": 26, "name": "sawyer", "plural": "sawyers", "doing": "sawing", "works_at": "Sawpit", "limited_by": "Planks", "uses_tool": true },
        { "id": 27, "name": "mason", "plural": "masons", "doing": "dressing stone", "works_at": "MasonsYard", "limited_by": "CutStone", "uses_tool": true },
        { "id": 28, "name": "clay digger", "plural": "clay diggers", "doing": "digging clay", "works_at": "ClayPit", "limited_by": "Clay", "uses_tool": true },
        { "id": 29, "name": "potter", "plural": "potters", "doing": "firing clay", "works_at": "Kiln", "limited_by": "Bricks", "uses_tool": true },

        // ⚠️ 9 → 10 WHEN THE QUARRIER SHIPPED (D434) — this row's job is to be an id the enum
        // cannot name, and 9 stopped being one. The fisherman's move, again; 15 → 16 when the tailor shipped (D661);
        // 16 → 17 when the carpenter did (D678); 18 → 20 when the brewer and the tavern keeper did (D836); 20 → 21 when the groundskeeper did (D908); 21 → 22 when the herbalist did (D957).
        { "id": 30, "name": "boatman",   "plural": "boatmen",     "doing": "at the water",       "works_at": 10,              "limited_by": "Produce" }
      ],

      "buildings": [
        { "id": 0, "name": "granary",          "stores": "Granary", "store_capacity": 2500, "work_ticks": 60, "materials": [ { "goods": "Logs", "amount": 40 }, { "goods": "Stone", "amount": 10 } ] },
        { "id": 1, "name": "warehouse",     "stores": "Warehouse",                            "work_ticks": 45, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 8 } ] },
        { "id": 2, "name": "market",           "stores": "Market",  "seats": 2,             "work_ticks": 50, "materials": [ { "goods": "Logs", "amount": 35 }, { "goods": "Stone", "amount": 10 } ] },
        { "id": 3, "name": "woodcutter's hut",                      "seats": 3,             "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 3 } ] },
        { "id": 4, "name": "stockpile",        "stores": "Pile" },
        { "id": 5, "name": "house",            "house_capacity": 5,                         "work_ticks": 30, "materials": [ { "goods": "Logs", "amount": 30 } ] },
        { "id": 6, "name": "builder's hut", "seats": 3 },
        { "id": 7, "name": "gatherer's hut", "seats": 2,            "gathering_radius": 8,  "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 3 } ] },
        { "id": 8, "name": "forester's hut",                                                "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 3 } ] },
        { "id": 9, "name": "farmhouse",                             "seats": 2, "local_store_cap": 100, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 3 } ] },

        // The modder's own building. Nothing in the sim has ever heard of it.
        //
        // ⭐⭐ AND IT DELIBERATELY SITS AT THE LIBRARY'S OWN ID, WHICH IS NOT A COINCIDENCE. It is
        // what caught the literacy gate asking `kind == BuildingKind.Library` instead of asking the
        // ROW whether it has shelves — *a modder's boathouse refused for want of literacy it had
        // no use for.* **Do not move it off 10 to tidy up.**
        { "id": 10, "name": "boathouse", "stores": "Warehouse", "store_capacity": 200, "seats": 2, "local_store_cap": 40, "work_ticks": 25, "materials": [ { "goods": "Logs", "amount": 15 }, { "goods": "Stone", "amount": 2 } ] },

        // ⭐ The modder's own CIVIC building, at the id the town hall holds in the shipped
        // catalogue (D252). Two things at once: the validator refuses a catalogue missing a
        // built-in id, so a row has to be here at all — and `civic` and `singleton` are columns a
        // modder can reach in JSON, which is the claim this whole file exists to make.
        { "id": 11, "name": "moot hall", "civic": true, "singleton": true, "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 20 } ] },

        // ⭐ THE FISHING HUT, AND `must_touch` IS A COLUMN A MODDER CAN REACH — which is the
        // claim this file exists to make, applied to the newest kind of placement rule.
        { "id": 12, "name": "fishing hut", "seats": 4, "local_store_cap": 840, "must_touch": "Water", "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 3 } ]},
        { "id": 13, "name": "hunter's lodge", "seats": 3, "hunting_radius": 12, "local_store_cap": 2700, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 40 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 14, "name": "longhouse", "stores": "Warehouse", "store_capacity": 900, "extent_width": 3, "extent_height": 1, "work_ticks": 45, "materials": [ { "goods": "Logs", "amount": 30 } ] },
        { "id": 15, "name": "smithy", "seats": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },

        // ⭐ `draws_water` IS A COLUMN A MODDER CAN REACH (D427) — the well's reason to exist.
        { "id": 16, "name": "well", "draws_water": true, "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 10 }, { "goods": "Stone", "amount": 5 } ] },
        { "id": 17, "name": "quarry", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 } ] },
        { "id": 18, "name": "iron mine", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 15 } ] },
        { "id": 19, "name": "mill", "seats": 2, "extent_width": 2, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 24 } ] },
        { "id": 20, "name": "bakery", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 24 } ] },

        // ⭐ `spans_water` IS A COLUMN A MODDER CAN REACH (D546) — a bridge's reason to exist.
        { "id": 21, "name": "wooden bridge", "spans_water": true, "deck_tile_cost": 10, "work_ticks": 10, "materials": [ { "goods": "Logs", "amount": 8 } ] },
        { "id": 22, "name": "stone bridge", "spans_water": true, "deck_tile_cost": 8, "rebuilds": "Bridge", "work_ticks": 15, "materials": [ { "goods": "Stone", "amount": 12 } ] },
        { "id": 23, "name": "barn", "stores": "Barn", "store_capacity": 1200, "seats": 2, "local_store_cap": 2700, "extent_width": 3, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 40 } ] },
        { "id": 24, "name": "trading post", "stores": "TradingPost", "store_capacity": 800, "seats": 1, "must_touch": "Water", "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 } ] },
        { "id": 25, "name": "pasture fence", "encloses_pasture": true, "work_ticks": 2, "materials": [ { "goods": "Logs", "amount": 1 } ] },
        { "id": 26, "name": "tailor's shop", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 9 } ] },
        { "id": 27, "name": "workshop", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 28, "name": "stone cottage", "house_capacity": 5, "local_store_cap": 600, "winter_firewood": 12, "work_ticks": 45, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "Stone", "amount": 30 } ] },
        { "id": 29, "name": "insulated manor", "house_capacity": 5, "local_store_cap": 800, "winter_firewood": 5, "work_ticks": 60, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 45 } ] },
        { "id": 30, "name": "school", "seats": 2, "extent_width": 2, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 31, "name": "brewery", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 32, "name": "tavern", "seats": 1, "extent_width": 2, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 33, "name": "market stall", "stores": "Market", "store_capacity": 4000, "seats": 1, "extent_width": 2, "work_ticks": 25, "materials": [ { "goods": "Logs", "amount": 18 }, { "goods": "Stone", "amount": 15 } ] },
        { "id": 34, "name": "small cemetery", "seats": 1, "graves": 20, "extent_width": 4, "extent_height": 5, "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 10 }, { "goods": "Stone", "amount": 5 } ] },
        { "id": 35, "name": "cemetery", "seats": 1, "graves": 42, "extent_width": 6, "extent_height": 7, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "Stone", "amount": 10 } ] },
        { "id": 36, "name": "large cemetery", "seats": 1, "graves": 80, "extent_width": 8, "extent_height": 10, "work_ticks": 60, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 20 } ] },
        { "id": 37, "name": "great library", "shelves": 18, "holds_every_technique": true, "singleton": true, "extent_width": 3, "extent_height": 3, "work_ticks": 110, "materials": [ { "goods": "Logs", "amount": 70 }, { "goods": "Stone", "amount": 90 } ] },
        { "id": 38, "name": "herbalist's hut", "seats": 1, "gathering_radius": 8, "extent_width": 2, "extent_height": 2, "work_ticks": 30, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "Stone", "amount": 5 } ] },
        { "id": 39, "name": "infirmary", "seats": 1, "extent_width": 3, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 40, "name": "gravel road", "paves": 1, "work_ticks": 4, "materials": [ { "goods": "Stone", "amount": 2 } ] },
        { "id": 41, "name": "cobbled road", "paves": 2, "work_ticks": 8, "materials": [ { "goods": "Stone", "amount": 5 } ] },
        { "id": 42, "name": "fountain", "draws_water": true, "midsummer": true, "singleton": true, "extent_width": 2, "extent_height": 2, "work_ticks": 60, "materials": [ { "goods": "Stone", "amount": 40 } ] },
        { "id": 43, "name": "Shining Rock", "monument": true, "singleton": true, "work_ticks": 30, "materials": [ { "goods": "Stone", "amount": 10 } ] },
        { "id": 44, "name": "chapel", "seats": 1, "extent_width": 3, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 10 } ] },
        { "id": 45, "name": "church", "seats": 1, "extent_width": 3, "extent_height": 2, "work_ticks": 80, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "Stone", "amount": 60 } ] },
        { "id": 46, "name": "orchard", "seats": 2, "local_store_cap": 100, "extent_width": 2, "extent_height": 1, "work_ticks": 30, "materials": [ { "goods": "Logs", "amount": 20 } ] },
        { "id": 47, "name": "apiary", "seats": 1, "local_store_cap": 50, "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 10 } ] },
        { "id": 48, "name": "creamery", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 49, "name": "smokehouse", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 50, "name": "sawpit", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 6 } ] },
        { "id": 51, "name": "mason's yard", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
        { "id": 52, "name": "clay pit", "seats": 2, "must_touch": "Water", "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 15 } ] },
        { "id": 53, "name": "kiln", "seats": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "CutStone", "amount": 20 } ] },
        { "id": 54, "name": "holding pen", "holds_head": 10, "extent_width": 2, "extent_height": 2, "work_ticks": 10, "materials": [ { "goods": "Logs", "amount": 10 } ] }
      ]
    }
    """;

    internal static SimConfig ConfigWithABoathouse() =>
        SimConfigLoader.Parse(JsonWithABoathouse, "<modded>");

    private static SimWorld World(SimConfig config, out InMemoryLogSink sink)
    {
        sink = new InMemoryLogSink();
        return SimFactory.CreatePhase0(config, sink).World;
    }

    private static string Said(InMemoryLogSink sink)
    {
        var said = new System.Text.StringBuilder();
        foreach (LogEntry entry in sink.Entries)
        {
            said.Append(entry.Message).Append(" | ");
        }

        return said.ToString();
    }

    /// <summary>A tile the village may build on, found rather than assumed.</summary>
    internal static GridPos SomewhereBuildable(SimWorld world)
    {
        for (int y = 0; y < world.Map.Height; y++)
        {
            for (int x = 0; x < world.Map.Width; x++)
            {
                var at = new GridPos(x, y);
                if (world.Map.TerrainAt(at) == Terrain.Grass
                    && world.CanBuildAt(BuildingKind.Granary, at).Allowed)
                {
                    return at;
                }
            }
        }

        throw new System.InvalidOperationException("No buildable tile in the valley.");
    }

    // -----------------------------------------------------------------
    //  It loads, and the sim knows what it is
    // -----------------------------------------------------------------

    [Fact]
    public void AModderCanAddABuildingInDataAlone()
    {
        SimWorld world = World(ConfigWithABoathouse(), out _);
        BuildingsCatalog catalog = world.BuildingsCatalog;

        // 12 → 13 when the fishing hut shipped (2026-09-02); → 14 with the hunter's lodge
        // (2026-09-03); → 15 with the longhouse, the first building that is not one tile
        // (2026-09-06, D320); → 16 with the smithy (2026-09-18, D391); → 17 with the well (D427);
        // → 18 with the quarry (D434); → 21 with the mill and the bakery (D522); → 23 with the two
        // bridges (D546); → 25 with the barn and the trading post (D590); → 26 with the pasture fence (D598); → 27 with the
        // tailor's shop (D661); → 28 with the workshop (D678); → 30 with the stone cottage and the manor (D720); → 31 with the school (D755). The modder's boathouse sits inside the range, at the library's id, on purpose.
        Assert.Equal(55, catalog.Count); // → 55 with the holding pen (D1344); → 54 with 7H's four (D1255); → 50 with the creamery and the smokehouse (7G, D1253); → 48 with the orchard and the apiary (7C, D1236); → 46 with the chapel and the church (7B, D1231); → 44 with the fountain and the Shining Rock (W12, D1115); → 42 with the gravel and cobbled roads (W9, D1026); → 40 with the infirmary (D984); → 39 with the herbalist's hut (D957); → 31 with the school (D755); → 33 with the brewery and the tavern (D836); → 34 with the market stall (D854); → 37 with the three cemeteries (D908); → 38 with the great library (D927)

        // ⭐ Everything the sim used to answer with a switch, answered for a building no switch has
        // ever named.
        Assert.Equal("boathouse", catalog.NameOf(Boathouse));

        // ⭐ And a modder's row on the RETIRED id 14 (D571) is an ordinary store — nothing of the longhouse's
        // dwelling machinery is left to make it anything else.
        Assert.True(catalog.Has((int)BuildingKind.Longhouse));
        Assert.Equal(StoreKind.Warehouse, catalog.StoresAs(BuildingKind.Longhouse));
        Assert.Equal(0, catalog[BuildingKind.Longhouse].HouseCapacity);
        Assert.Equal(StoreKind.Warehouse, catalog.StoresAs(Boathouse));
        Assert.Equal(200, catalog[Boathouse].StoreCapacity);
        Assert.Equal(2, catalog[Boathouse].Seats);
        Assert.Equal(40, catalog[Boathouse].LocalStoreCap);

        BuildingRecipe recipe = catalog.RecipeOf(BoathouseId);
        Assert.Equal(15, recipe.Of(Goods.Logs));
        Assert.Equal(2, recipe.Of(Goods.Stone));
        Assert.Equal(25, recipe.WorkTicks);

        _output.WriteLine($"{catalog.NameOf(Boathouse)} — {recipe.Describe(world.GoodsCatalog)}, "
            + $"{recipe.WorkTicks} ticks");
    }

    /// <summary>
    /// ⭐⭐ A modded trade staffs a modded building — the seam `jobs-catalog.md §3` recorded.
    /// </summary>
    /// <remarks>
    /// That spec said <em>"until buildings land, a modded trade can only staff a building that
    /// already exists"</em>. <b>This is the sentence being retired</b>: <c>works_at: 10</c> names a
    /// building the enum has no word for, and the relation resolves in both directions.
    /// </remarks>
    [Fact]
    public void AModdedTradeCanStaffAModdedBuilding()
    {
        SimWorld world = World(ConfigWithABoathouse(), out _);

        Assert.Equal(Boathouse, world.JobsCatalog.WorksAt(Boatman));
        Assert.Equal(BoathouseId, world.JobsCatalog.WorksAtId(Boatman));
        Assert.Equal(Boatman, world.BuildingsCatalog.EmployedBy(Boathouse));
    }

    /// <summary>⭐ And it can actually be put up, and named, and worked at.</summary>
    /// <remarks>
    /// <b>The catalogue answering questions is not the same as the village raising one.</b> This
    /// walks the whole path — marked, priced, built, named, and a workplace standing where it was
    /// finished with the seats and the buffer its row asked for.
    /// </remarks>
    [Fact]
    public void TheVillageRaisesItAndWorksAtIt()
    {
        SimWorld world = World(ConfigWithABoathouse(), out InMemoryLogSink sink);
        GridPos site = SomewhereBuildable(world);

        PlacementVerdict verdict = world.Mark(Boathouse, site);
        Assert.True(verdict.Allowed, verdict.Reason);
        Assert.Contains("boathouse", Said(sink), System.StringComparison.Ordinal);

        // Finish it the way a builder would, then check what stands there.
        Workplace built = FinishTheSiteAt(world, site);
        _output.WriteLine($"finished: {built.Name}");

        StoreBuilding? store = null;
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            if (world.StoreBuildings[i].Tile == site)
            {
                store = world.StoreBuildings[i];
            }
        }

        Assert.NotNull(store);
        Assert.Equal(StoreKind.Warehouse, store!.Kind);
        Assert.Equal(200, store.Store.Capacity);

        Workplace? stall = null;
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            if (world.Workplaces[i].Tile == site && !world.Workplaces[i].IsSite)
            {
                stall = world.Workplaces[i];
            }
        }

        Assert.NotNull(stall);
        Assert.Equal(Boatman, stall!.Kind);
        Assert.Equal(2, stall.Capacity);
        Assert.Equal(40, stall.Store.Capacity);
    }

    /// <summary>The built-in ten are untouched by an addition above them.</summary>
    [Fact]
    public void TheBuiltInTenAreUntouchedByAdditions()
    {
        BuildingsCatalog catalog = World(ConfigWithABoathouse(), out _).BuildingsCatalog;

        Assert.Equal("granary", catalog.NameOf(BuildingKind.Granary));
        Assert.Equal("stockpile", catalog.NameOf(BuildingKind.Pile));
        Assert.Equal("farmhouse", catalog.NameOf(BuildingKind.Farmhouse));
        Assert.Equal(StoreKind.Granary, catalog.StoresAs(BuildingKind.Granary));
        Assert.Equal(JobKind.Forager, catalog.EmployedBy(BuildingKind.GathererHut));
    }

    /// <summary>
    /// ⭐⭐ The id is the contract; the order of the lines in the file is not.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THIS TEST EXISTS BECAUSE ITS SIBLINGS ARE GREEN AND BLIND WITHOUT IT, AND THAT IS
    /// MEASURED RATHER THAN FEARED.</b> Breaking <see cref="JobsCatalog"/> to place rows by
    /// <em>file position</em> instead of by their stated id left <b>eight of nine</b> guards in
    /// <see cref="ModdedJobTests"/> passing (D218), because the catalogue there happens to list its
    /// rows in id order — so the two are indistinguishable. <b>D157's finding, third instance.</b>
    /// </para>
    /// <para>
    /// The only cure is a file whose positions disagree with its ids. <em>What the bug looks like
    /// is why it matters: a modder sorts their file alphabetically, and every building in the
    /// village quietly means a different one. Nothing thrown, nothing to see.</em>
    /// </para>
    /// </remarks>
    [Fact]
    public void ReorderingTheFileDoesNotReinterpretTheBuildings()
    {
        string shuffled = """
        {
          "buildings": [
            { "id": 10, "name": "boathouse",       "stores": "Warehouse",    "store_capacity": 200, "work_ticks": 25, "materials": [ { "goods": "Logs", "amount": 15 } ] },
            { "id": 9,  "name": "farmhouse",       "seats": 2, "local_store_cap": 100,         "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 } ] },
            { "id": 8,  "name": "forester's hut",                                              "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 } ] },
            { "id": 7,  "name": "gatherer's hut",  "seats": 2, "gathering_radius": 8,           "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 } ] },
            { "id": 6,  "name": "builder's hut", "seats": 3 },
            { "id": 5,  "name": "house",           "house_capacity": 5,                        "work_ticks": 30, "materials": [ { "goods": "Logs", "amount": 30 } ] },
            { "id": 11, "name": "moot hall",       "civic": true, "singleton": true,           "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 20 } ] },
            { "id": 12, "name": "fishing hut",     "seats": 4, "local_store_cap": 840, "must_touch": "Water",            "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 } ] },
            { "id": 13, "name": "hunter's lodge", "seats": 3, "hunting_radius": 12, "local_store_cap": 2700, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 40 } ] },
            { "id": 14, "name": "longhouse",      "stores": "Warehouse", "store_capacity": 900, "extent_width": 3, "work_ticks": 45, "materials": [ { "goods": "Logs", "amount": 30 } ] },
            { "id": 15, "name": "smithy",         "seats": 2,                                     "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 } ] },
            { "id": 16, "name": "well",           "draws_water": true,                            "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 10 } ] },
            { "id": 17, "name": "quarry",         "seats": 2,                                     "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 } ] },
            { "id": 18, "name": "iron mine",      "seats": 2,                                     "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 } ] },
            { "id": 19, "name": "mill",           "seats": 2,                                     "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 } ] },
            { "id": 20, "name": "bakery",         "seats": 2,                                     "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 } ] },
            { "id": 22, "name": "stone bridge",   "spans_water": true, "deck_tile_cost": 8,        "work_ticks": 15, "materials": [ { "goods": "Stone", "amount": 12 } ] },
            { "id": 23, "name": "barn", "stores": "Barn", "store_capacity": 1200, "seats": 2, "local_store_cap": 2700, "extent_width": 3, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 40 } ] },
            { "id": 24, "name": "trading post", "stores": "TradingPost", "store_capacity": 800, "seats": 1, "must_touch": "Water", "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 } ] },
            { "id": 25, "name": "pasture fence", "encloses_pasture": true, "work_ticks": 2, "materials": [ { "goods": "Logs", "amount": 1 } ] },
            { "id": 26, "name": "tailor's shop", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 9 } ] },
            { "id": 27, "name": "workshop", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
            { "id": 29, "name": "insulated manor", "house_capacity": 5, "local_store_cap": 800, "winter_firewood": 5, "work_ticks": 60, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 45 } ] },
            { "id": 30, "name": "school", "seats": 2, "extent_width": 2, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 12 } ] },
            { "id": 31, "name": "brewery", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
            { "id": 32, "name": "tavern", "seats": 1, "extent_width": 2, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 12 } ] },
            { "id": 33, "name": "market stall", "stores": "Market", "store_capacity": 4000, "seats": 1, "extent_width": 2, "work_ticks": 25, "materials": [ { "goods": "Logs", "amount": 18 }, { "goods": "Stone", "amount": 15 } ] },
            { "id": 34, "name": "small cemetery", "seats": 1, "graves": 20, "extent_width": 4, "extent_height": 5, "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 10 }, { "goods": "Stone", "amount": 5 } ] },
            { "id": 35, "name": "cemetery", "seats": 1, "graves": 42, "extent_width": 6, "extent_height": 7, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "Stone", "amount": 10 } ] },
            { "id": 36, "name": "large cemetery", "seats": 1, "graves": 80, "extent_width": 8, "extent_height": 10, "work_ticks": 60, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 20 } ] },
            { "id": 37, "name": "great library", "shelves": 18, "holds_every_technique": true, "singleton": true, "extent_width": 3, "extent_height": 3, "work_ticks": 110, "materials": [ { "goods": "Logs", "amount": 70 }, { "goods": "Stone", "amount": 90 } ] },
            { "id": 38, "name": "herbalist's hut", "seats": 1, "gathering_radius": 8, "extent_width": 2, "extent_height": 2, "work_ticks": 30, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "Stone", "amount": 5 } ] },
            { "id": 39, "name": "infirmary", "seats": 1, "extent_width": 3, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 12 } ] },
            { "id": 41, "name": "cobbled road", "paves": 2, "work_ticks": 8, "materials": [ { "goods": "Stone", "amount": 5 } ] },
            { "id": 40, "name": "gravel road", "paves": 1, "work_ticks": 4, "materials": [ { "goods": "Stone", "amount": 2 } ] },
            { "id": 43, "name": "Shining Rock", "monument": true, "singleton": true, "work_ticks": 30, "materials": [ { "goods": "Stone", "amount": 10 } ] },
            { "id": 45, "name": "church", "seats": 1, "extent_width": 3, "extent_height": 2, "work_ticks": 80, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "Stone", "amount": 60 } ] },
            { "id": 46, "name": "orchard", "seats": 2, "local_store_cap": 100, "extent_width": 2, "extent_height": 1, "work_ticks": 30, "materials": [ { "goods": "Logs", "amount": 20 } ] },
            { "id": 47, "name": "apiary", "seats": 1, "local_store_cap": 50, "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 10 } ] },
            { "id": 48, "name": "creamery", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
            { "id": 49, "name": "smokehouse", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
            { "id": 50, "name": "sawpit", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 6 } ] },
            { "id": 51, "name": "mason's yard", "seats": 2, "extent_width": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 }, { "goods": "Stone", "amount": 12 } ] },
            { "id": 52, "name": "clay pit", "seats": 2, "must_touch": "Water", "work_ticks": 20, "materials": [ { "goods": "Logs", "amount": 15 } ] },
            { "id": 53, "name": "kiln", "seats": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "CutStone", "amount": 20 } ] },
            { "id": 54, "name": "holding pen", "holds_head": 10, "extent_width": 2, "extent_height": 2, "work_ticks": 10, "materials": [ { "goods": "Logs", "amount": 10 } ] },
            { "id": 44, "name": "chapel", "seats": 1, "extent_width": 3, "extent_height": 2, "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 30 }, { "goods": "Stone", "amount": 10 } ] },
            { "id": 42, "name": "fountain", "draws_water": true, "midsummer": true, "singleton": true, "extent_width": 2, "extent_height": 2, "work_ticks": 60, "materials": [ { "goods": "Stone", "amount": 40 } ] },
            { "id": 28, "name": "stone cottage", "house_capacity": 5, "local_store_cap": 600, "winter_firewood": 12, "work_ticks": 45, "materials": [ { "goods": "Logs", "amount": 20 }, { "goods": "Stone", "amount": 30 } ] },
            { "id": 21, "name": "wooden bridge",  "spans_water": true, "deck_tile_cost": 10,       "work_ticks": 10, "materials": [ { "goods": "Logs", "amount": 8 } ] },
            { "id": 4,  "name": "stockpile",       "stores": "Pile" },
            { "id": 3,  "name": "woodcutter's hut", "seats": 3,                                "work_ticks": 40, "materials": [ { "goods": "Logs", "amount": 25 } ] },
            { "id": 2,  "name": "market",          "stores": "Market", "seats": 2,             "work_ticks": 50, "materials": [ { "goods": "Logs", "amount": 35 } ] },
            { "id": 1,  "name": "warehouse",    "stores": "Warehouse",                           "work_ticks": 45, "materials": [ { "goods": "Logs", "amount": 30 } ] },
            { "id": 0,  "name": "granary",         "stores": "Granary", "store_capacity": 2500, "work_ticks": 60, "materials": [ { "goods": "Logs", "amount": 40 } ] }
          ]
        }
        """;

        SimConfig config = SimConfigLoader.Parse(shuffled, "<shuffled>");
        var catalog = new BuildingsCatalog(
            config.BuildingRows, new JobsCatalog(config.JobsCatalog));

        // ⛔ If position won, `BuildingKind.Granary` would read "boathouse" here — a village whose
        // every building quietly means something else.
        Assert.Equal("granary", catalog.NameOf(BuildingKind.Granary));
        Assert.Equal("warehouse", catalog.NameOf(BuildingKind.Warehouse));
        Assert.Equal("farmhouse", catalog.NameOf(BuildingKind.Farmhouse));
        Assert.Equal("boathouse", catalog.NameOf(Boathouse));

        // The row that sits in the MIDDLE of a descending list is the sharpest one here (D252).
        // Id 11 is listed sixth of twelve, so a catalogue that indexed by position would read it
        // as the house -- which is exactly D218's finding, that a fixture listing rows in id
        // order cannot tell id from position.
        Assert.Equal("moot hall", catalog.NameOf(BuildingKind.TownHall));
        Assert.True(catalog[BuildingKind.TownHall]!.Civic);

        // And the columns follow their rows, not their lines.
        Assert.Equal(StoreKind.Granary, catalog.StoresAs(BuildingKind.Granary));
        Assert.Equal(2500, catalog[BuildingKind.Granary].StoreCapacity);
        Assert.Equal(8, catalog[BuildingKind.GathererHut].GatheringRadius);
    }

    // -----------------------------------------------------------------
    //  What is refused, and why
    // -----------------------------------------------------------------

    [Fact]
    public void TwoBuildingsSharingAnIdAreRefusedAtLoad()
    {
        string clashing = JsonWithABoathouse.Replace(
            "{ \"id\": 10, \"name\": \"boathouse\"",
            "{ \"id\": 9, \"name\": \"boathouse\"",
            System.StringComparison.Ordinal);

        SimConfigException blew = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(clashing, "<clashing>"));

        _output.WriteLine(blew.Message);
        Assert.Contains("repeats id", blew.Message, System.StringComparison.Ordinal);
    }

    /// <summary>
    /// ⛔ A catalogue that drops a built-in is refused, and it names which one.
    /// </summary>
    /// <remarks>
    /// <b>⚠️ The first draft of this guard renumbered the forester's hut to 88 rather than deleting
    /// it, and a different check caught it first</b> — <em>"stores nothing, employs nobody and
    /// houses nobody"</em>, because no trade's <c>works_at</c> pointed at 88. The refusal was
    /// correct and the guard was proving the wrong sentence. <em>A test that goes red for the wrong
    /// reason is a test that is not watching what it says it watches.</em>
    /// </remarks>
    /// <summary>⛔ Row 14 is RETIRED (D571): a catalogue without it is whole, and the slot answers empty.</summary>
    [Fact]
    public void ACatalogueWithoutTheRetiredLonghouseRowLoads()
    {
        var kept = new System.Text.StringBuilder();
        foreach (string line in JsonWithABoathouse.Split('\n'))
        {
            // By name, not by id: since D590 the merchant's job row is id 14 too, and dropping it is a different test.
            if (!line.Contains("\"name\": \"longhouse\"", System.StringComparison.Ordinal))
            {
                kept.Append(line).Append('\n');
            }
        }

        string without = kept.ToString();
        Assert.DoesNotContain("longhouse", without, System.StringComparison.Ordinal);

        SimConfig config = SimConfigLoader.Parse(without, "<retired>");
        var catalog = new BuildingsCatalog(config.BuildingRows, new JobsCatalog(config.JobsCatalog));
        Assert.Equal(55, catalog.Count); // → 55 with the holding pen (D1344); → 54 with 7H's four (D1255); → 50 with the creamery and the smokehouse (7G, D1253); → 48 with the orchard and the apiary (7C, D1236); → 46 with the chapel and the church (7B, D1231); → 44 with the fountain and the Shining Rock (W12, D1115); → 42 with the two roads (W9, D1026); → 40 with the infirmary (D984); → 39 with the herbalist's hut (D957); 23 → 25 with the barn and the trading post (D590); → 26 with the pasture fence (D598); → 27 with the tailor's shop (D661); → 28 with the workshop (D678); → 30 with the house ladder (D720) → 31 with the school (D755) → 33 with the brewery and the tavern (D836) → 34 with the market stall (D854); → 37 with the three cemeteries (D908); → 38 with the great library (D927)
        Assert.False(catalog.Has((int)BuildingKind.Longhouse));
        Assert.True(catalog.Has((int)BuildingKind.Smithy));

        // ⛔ And the retired list is exactly that one id: a widened exemption scored zero against this file's
        // missing-id guard as first written (its id-8 strike is refused by another check first), so the list is pinned.
        Assert.Equal(
            new[] { BuildingKind.Longhouse },
            System.Enum.GetValues<BuildingKind>().Where(BuildingKinds.IsRetired).ToArray());
    }

    /// <summary>⛔ A row that houses anybody must be a house (D571, narrowed at D720): `house_capacity` on a row off the house's ground or with no larder is refused in words.</summary>
    [Fact]
    public void HouseCapacityOnARowThatIsNotAHouseIsRefused()
    {
        string withBeds = JsonWithABoathouse.Replace(
            "\"name\": \"boathouse\", \"stores\": \"Warehouse\",",
            "\"name\": \"boathouse\", \"house_capacity\": 4, \"stores\": \"Warehouse\",",
            System.StringComparison.Ordinal);
        Assert.NotEqual(JsonWithABoathouse, withBeds);

        SimConfigException blew = Assert.Throws<SimConfigException>(() => SimConfigLoader.Parse(withBeds, "<beds>"));
        Assert.Contains("house_capacity", blew.Message, System.StringComparison.Ordinal);
        Assert.Contains("id 10", blew.Message, System.StringComparison.Ordinal);

        // And the shipped file, which has beds only on the house, still loads.
        Assert.NotNull(ShippedConfig.Load().BuildingRows);
    }

    [Fact]
    public void ACatalogueMissingABuiltInIsRefusedAtLoad()
    {
        // Struck out by line rather than by an exact substring — the first attempt matched on the
        // row's padding and silently changed nothing.
        var kept = new System.Text.StringBuilder();
        foreach (string line in JsonWithABoathouse.Split('\n'))
        {
            if (!line.Contains("\"id\": 8,", System.StringComparison.Ordinal))
            {
                kept.Append(line).Append('\n');
            }
        }

        string missing = kept.ToString();
        Assert.DoesNotContain("forester's hut", missing, System.StringComparison.Ordinal);

        SimConfigException blew = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(missing, "<missing>"));

        _output.WriteLine(blew.Message);
        Assert.Contains("missing id 8", blew.Message, System.StringComparison.Ordinal);
    }

    /// <summary>
    /// ⛔ A modded workplace must state its seats — the exemption does not stretch to reach it.
    /// </summary>
    /// <remarks>
    /// This is what makes `buildings-catalog.md §2.2`'s exemption honest rather than a hole. Six
    /// built-in buildings leave a capacity null because <see cref="VillageEconomy"/> solves for
    /// them; a modded one has nothing to appeal to, and left null it would throw <b>on the tick the
    /// building was finished</b> rather than at load.
    /// </remarks>
    [Fact]
    public void AModdedWorkplaceWithNoSeatsIsRefusedAtLoad()
    {
        string seatless = JsonWithABoathouse.Replace(
            "\"store_capacity\": 200, \"seats\": 2,",
            "\"store_capacity\": 200,",
            System.StringComparison.Ordinal);

        SimConfigException blew = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(seatless, "<seatless>"));

        _output.WriteLine(blew.Message);
        Assert.Contains("seats", blew.Message, System.StringComparison.Ordinal);
    }

    /// <summary>Build the site standing at a tile, the way a builder's crew would.</summary>
    internal static Workplace FinishTheSiteAt(SimWorld world, GridPos site)
    {
        Workplace? found = null;
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            if (world.Workplaces[i].Tile == site && world.Workplaces[i].IsSite)
            {
                found = world.Workplaces[i];
            }
        }

        Assert.NotNull(found);

        ConstructionSite plan = found!.Construction!;
        foreach (MaterialCost owed in plan.Recipe.Materials)
        {
            plan.Deliver(owed.Goods, owed.Amount);
        }

        while (!plan.IsFinished)
        {
            plan.Work();
        }

        world.Complete(found);
        return found;
    }
}

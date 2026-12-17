using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐⭐ Slice 2 of <c>goods-catalog.md</c> — <b>proving a modder can add a good</b>.
/// </summary>
/// <remarks>
/// <para>
/// <b>D82's lesson, applied: the new good is what proves the refactor.</b> When goods became an
/// index, Joe's call was to do the refactor <em>when the first new good lands, not before and not
/// after — so the good is what proves the refactor.</em> Slices 1 and 1b made a good a row and
/// opened the set; **without this file none of that is proven**, only asserted.
/// </para>
/// <para>
/// <b>⛔ NO NEW GOOD SHIPS INTO THE GAME.</b> The seventh good exists only inside these tests. The
/// proof is the test, not content nobody asked for — adding <c>pitch</c> to the shipped catalogue
/// would be inventing content under cover of an infrastructure slice.
/// </para>
/// <para>
/// <b>⭐ IT GOES THROUGH REAL JSON, and that is the whole point.</b> Constructing
/// <see cref="GoodRow"/> objects in C# would prove that the sim can hold seven goods; it would not
/// prove that <b>a modder editing a data file</b> can add one, which is D168's actual promise:
/// *"modders should be able to add buildings, essentially add anything to the game."*
/// </para>
/// </remarks>
public sealed class ModdedGoodTests
{
    private readonly ITestOutputHelper _output;

    public ModdedGoodTests(ITestOutputHelper output) => _output = output;

    /// <summary>
    /// The id the modded good takes — <b>the first free one above the built-ins</b>.
    /// </summary>
    /// <remarks>
    /// ⛔⛔ <b>THIS WAS 6, AND 6 STOPPED BEING FREE THE DAY FISH SHIPPED.</b> The validator
    /// checks that every built-in ID is PRESENT, not what it is called — so a row named "pitch"
    /// sitting at 6 satisfied <c>Goods.Fish</c>'s slot, and this whole file went on claiming to
    /// prove *"a good the enum has never heard of"* while testing one the enum knows perfectly
    /// well. **It passed the entire time.** Found when <c>Meat</c> and <c>Leather</c> took 7 and
    /// 8 and the loader finally said something.
    /// </remarks>
    // ⚠️ AND 9 STOPPED BEING FREE THE DAY WHEAT SHIPPED (D348). The loader said so —
    // *"crop 'wheat' yields pitch, which nobody can eat"* — which is the crop validator
    // reading the modded catalogue and finding tar where the grain should be.
    // ⚠️ AND 10 STOPPED BEING FREE THE DAY IRON TOOLS SHIPPED (D446) — the third time, so the
    // validator's "missing id" sentence is what bumps it, not a test going quietly wrong.
    // ⚠️ AND 11 AND 12 THE DAY FLOUR AND BREAD SHIPPED (D522) — the fourth time.
    // ⚠️ AND 13 → 14 THE DAY HAY SHIPPED (D590) — the fifth time.
    // ⛔ AND 14 WAS CLOTHING'S FROM D659 TO D678 AND NOBODY MOVED IT — the exact bug this remark describes, a fourth time:
    // the validator checks that every built-in id is PRESENT, so a row named "pitch" at 14 satisfied clothing's slot
    // and this file went on "proving" a modded good for two slices while testing clothing under another name. Found
    // when the handcart took 15 (D678) and the loader finally said something. 14 → 16, with clothing and handcarts
    // restated by their own names.
    // ⚠️ AND 16 → 17 THE DAY BARLEY SHIPPED (D825) — the sixth time; the loader said so this time (the barley crop row
    // would have yielded pitch).
    // ⛔ AND 17 → 18 THE DAY ALE SHIPPED (D836) — the seventh time, and THE LOADER SAID NOTHING: pitch at 17 filled ale's slot
    // exactly as it once filled clothing's, and every test here stayed green. Found by reading this file for the move, not
    // by a red.
    // ⛔ AND 20 → 22 THE DAY THE WOOL COAT SHIPPED (D1042) — the ninth time, and AGAIN THE LOADER SAID NOTHING for one step: wool took
    // 20 in W10 step 3 (D1041) and pitch filled its slot with every test green; the wool coat's 21 was the first id nothing here
    // covered, and only that refused the file.
    private const int PitchId = 54; // 48 until 7H's six materials took 48–53 (D1255); 44 until 7G's milk, cheese and the smoked goods took 44–47 (D1253); 41 until 7F's pork, chicken and eggs took 41–43 (D1249); 35 until 7E's nuts, roots and game took 35–40 (D1246); 30 until the garden's five took 30–34 (7D, D1243); 29 until rye took 29 (7D, D1241); 22 until the orchard's fruit, honey and the three drinks took 22–28 (7C, D1236); 20 until wool and the wool coat took 20 and 21 (D1041, D1042); 18 until herbs and remedy took 18 and 19 (D957)

    private static Goods Pitch => (Goods)PitchId;

    /// <summary>
    /// A config with a seventh good, written the way a modder would write it.
    /// </summary>
    /// <remarks>
    /// The built-ins have to be restated because a <c>goods</c> array <b>replaces</b> the
    /// list rather than appending to it — the same wholesale-replacement rule
    /// <c>household_names</c> and <c>skills</c> follow, and the validator refuses a catalogue
    /// missing a built-in id precisely so this cannot be got half-right.
    /// </remarks>
    private static string JsonWithPitch => """
    {
      "goods": [
        { "id": 0, "name": "forage", "category": "Food",     "stored_by": ["Granary", "Market", "Cart"] },
        { "id": 1, "name": "logs", "category": "Materials",     "source_name": "woodland",     "yield_per_tile": 12, "stored_by": ["Warehouse"] },
        { "id": 2, "name": "firewood", "category": "FuelAndGoods", "stored_by": ["Warehouse", "Market", "Cart"] },
        { "id": 3, "name": "stone", "category": "Materials",    "source_name": "a stone seam", "yield_per_tile": 12, "stored_by": ["Warehouse", "Cart"], "face_dig_ticks": 4, "face_per_dig": 10, "face_digs_per_stint": 4 },
        { "id": 4, "name": "stone tools", "category": "FuelAndGoods", "stored_by": ["Warehouse", "Cart"],
          "tool_uses": 150, "tool_speed_bonus_percent": 34, "tool_yield_bonus_percent": 25,
          "forged_from": [{ "goods": "Stone", "amount": 2 }, { "goods": "Logs", "amount": 1 }] },
        { "id": 5, "name": "iron", "category": "Materials",     "source_name": "an iron seam", "yield_per_tile": 8,  "stored_by": ["Warehouse", "Cart"], "face_dig_ticks": 6, "face_per_dig": 5, "face_digs_per_stint": 8 },
        { "id": 6, "name": "fish", "category": "Food", "food_group": "Fish",     "source_name": "the river",    "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
        { "id": 7, "name": "meat", "category": "Food", "food_group": "Meat",     "source_name": "the woods",    "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
        { "id": 8, "name": "leather", "category": "Materials",  "source_name": "the woods",    "stored_by": ["Warehouse", "Cart"] },
        { "id": 9, "name": "wheat", "category": "Food", "food_group": "Grain",    "source_name": "the fields",   "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
        { "id": 10, "name": "iron tools", "category": "FuelAndGoods", "stored_by": ["Warehouse", "Cart"],
          "tool_uses": 250, "tool_speed_bonus_percent": 50, "tool_yield_bonus_percent": 35,
          "forged_from": [{ "goods": "Iron", "amount": 4 }, { "goods": "Firewood", "amount": 4 }], "firing_from_the_woodpile": true },
        { "id": 11, "name": "flour", "category": "Materials",   "stored_by": ["Warehouse", "Cart"] },
        { "id": 12, "name": "bread", "category": "Food", "food_group": "Grain",        "nutrition": 2, "stored_by": ["Granary", "Market", "Cart"] },
        { "id": 13, "name": "hay",   "category": "Materials",   "stored_by": ["Barn"] },
        { "id": 14, "name": "clothing", "category": "Materials", "coat_winters": 3, "stored_by": ["Warehouse", "Cart", "Pile"] },
        { "id": 15, "name": "handcarts", "category": "Materials", "trade_worth": 20, "stored_by": ["Warehouse", "Cart", "Pile"],
          "made_from": [{ "goods": "Logs", "amount": 10 }] },

        { "id": 16, "name": "barley", "category": "Food", "food_group": "Grain",   "source_name": "the fields",   "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
        { "id": 17, "name": "ale", "category": "FuelAndGoods", "trade_worth": 2, "source_name": "the brewery", "stored_by": ["Warehouse", "Cart"] },

        { "id": 18, "name": "herbs", "category": "FuelAndGoods", "source_name": "the herbalist's hut", "stored_by": ["Hut"] },
        { "id": 19, "name": "remedy", "category": "FuelAndGoods", "trade_worth": 3, "source_name": "the herbalist's hut", "stored_by": ["Hut"] },

        { "id": 20, "name": "wool", "category": "Materials", "trade_worth": 2, "source_name": "the barn", "stored_by": ["Warehouse", "Cart", "Pile"] },
        { "id": 21, "name": "wool coats", "category": "Materials", "trade_worth": 8, "coat_winters": 3, "coat_warmth": 2, "worn_from_age": 12,
          "sewn_from": [{ "goods": "Wool", "amount": 3 }], "stored_by": ["Warehouse", "Cart", "Pile"] },
          { "id": 22, "name": "apples", "category": "Food", "food_group": "Forage", "source_name": "the orchards", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
          { "id": 23, "name": "pears", "category": "Food", "food_group": "Forage", "source_name": "the orchards", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
          { "id": 24, "name": "cherries", "category": "Food", "food_group": "Forage", "source_name": "the orchards", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
          { "id": 25, "name": "honey", "category": "Food", "food_group": "Forage", "source_name": "the apiary", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
          { "id": 26, "name": "cider", "category": "FuelAndGoods", "trade_worth": 2, "source_name": "the brewery", "stored_by": ["Granary", "Cart"], "kept_with_food": true, "drink": true, "brewed_from": [{ "goods": "Apples", "amount": 20 }] },
          { "id": 27, "name": "perry", "category": "FuelAndGoods", "trade_worth": 2, "source_name": "the brewery", "stored_by": ["Granary", "Cart"], "kept_with_food": true, "drink": true, "brewed_from": [{ "goods": "Pears", "amount": 20 }] },
          { "id": 28, "name": "mead", "category": "FuelAndGoods", "trade_worth": 2, "source_name": "the brewery", "stored_by": ["Granary", "Cart"], "kept_with_food": true, "drink": true, "brewed_from": [{ "goods": "Honey", "amount": 20 }] },
          { "id": 29, "name": "rye", "category": "Food", "food_group": "Grain", "source_name": "the fields", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"] },
          { "id": 30, "name": "cabbage", "category": "Food", "food_group": "Forage", "source_name": "the gardens", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"], "garden": true },
          { "id": 31, "name": "onions", "category": "Food", "food_group": "Forage", "source_name": "the gardens", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"], "garden": true },
          { "id": 32, "name": "carrots", "category": "Food", "food_group": "Forage", "source_name": "the gardens", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"], "garden": true },
          { "id": 33, "name": "turnips", "category": "Food", "food_group": "Forage", "source_name": "the gardens", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"], "garden": true },
          { "id": 34, "name": "beans", "category": "Food", "food_group": "Forage", "source_name": "the gardens", "nutrition": 1, "stored_by": ["Granary", "Market", "Cart"], "garden": true },
          { "id": 35, "name": "nuts", "source_name": "the deep wood", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Forage", "category": "Food", "counted_as": "Produce", "wild_ground": "DeepWood", "foraged_in": "Fall" },
          { "id": 36, "name": "roots", "source_name": "the wood's edge", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Forage", "category": "Food", "counted_as": "Produce", "wild_ground": "WoodsEdge", "foraged_in": "Fall" },
          { "id": 37, "name": "venison", "source_name": "the deep wood", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Meat", "category": "Food", "counted_as": "Meat", "wild_ground": "DeepWood", "hides": true },
          { "id": 38, "name": "boar", "source_name": "the wood's edge", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Meat", "category": "Food", "counted_as": "Meat", "wild_ground": "WoodsEdge", "hides": true },
          { "id": 39, "name": "rabbit", "source_name": "the fields", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Meat", "category": "Food", "counted_as": "Meat", "wild_ground": "Fields", "catch": 300, "trapped": true },
          { "id": 40, "name": "wildfowl", "source_name": "the riverbank", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Poultry", "category": "Food", "counted_as": "Meat", "wild_ground": "Riverbank", "catch": 300 },
          { "id": 41, "name": "pork", "source_name": "the pigs", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Meat", "category": "Food", "counted_as": "Meat" },
          { "id": 42, "name": "chicken", "source_name": "the hens", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Poultry", "category": "Food", "counted_as": "Meat" },
          { "id": 43, "name": "eggs", "source_name": "the hens", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 1, "food_group": "Poultry", "category": "Food" },
          { "id": 44, "name": "milk", "source_name": "the herd", "stored_by": ["Granary", "Cart"], "kept_with_food": true, "food_group": "None", "category": "FuelAndGoods" },
          { "id": 45, "name": "cheese", "source_name": "the creamery", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 2, "trade_worth": 2, "food_group": "Meat", "category": "Food" },
          { "id": 46, "name": "smoked meat", "source_name": "the smokehouse", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 2, "trade_worth": 2, "food_group": "Meat", "category": "Food" },
          { "id": 47, "name": "smoked fish", "source_name": "the smokehouse", "stored_by": ["Granary", "Market", "Cart"], "nutrition": 2, "trade_worth": 2, "food_group": "Fish", "category": "Food" },
          { "id": 48, "name": "planks", "source_name": "the sawpit", "stored_by": ["Warehouse", "Cart", "Pile"], "trade_worth": 2, "food_group": "None", "category": "Materials", "until_made": "Logs" },
          { "id": 49, "name": "cut stone", "source_name": "the mason's yard", "stored_by": ["Warehouse", "Cart", "Pile"], "trade_worth": 3, "food_group": "None", "category": "Materials", "until_made": "Stone" },
          { "id": 50, "name": "clay", "source_name": "the clay pit", "stored_by": ["Warehouse", "Cart", "Pile"], "food_group": "None", "category": "Materials" },
          { "id": 51, "name": "bricks", "source_name": "the kiln", "stored_by": ["Warehouse", "Cart", "Pile"], "trade_worth": 2, "food_group": "None", "category": "Materials", "until_made": "Stone" },
          { "id": 52, "name": "roof tiles", "source_name": "the kiln", "stored_by": ["Warehouse", "Cart", "Pile"], "trade_worth": 2, "food_group": "None", "category": "Materials", "roof": true, "roof_lasts_percent": 300 },
          { "id": 53, "name": "slate", "source_name": "the mason's yard", "stored_by": ["Warehouse", "Cart", "Pile"], "trade_worth": 3, "food_group": "None", "category": "Materials", "until_made": "Stone", "roof": true, "roof_never_burns": true },

        // The modder's own good, above every built-in. Nothing in the sim has heard of it. 18 → 20 when herbs and remedy took 18
        // and 19 (W6 piece 2, D957) — the eighth time; 20 → 22 when wool and the wool coat took 20 and 21 (D1042) — the ninth; 30 → 35 when 7D's garden took 30–34 (D1243); 22 → 29 when 7C's fruit, honey and drinks took 22–28 (D1236) — the tenth; 29 → 30 when 7D's rye took 29 (D1241) — the eleventh; 35 → 41 when 7E's nuts, roots and game took 35–40 (D1246) — the twelfth; 41 → 44 when 7F's pork, chicken and eggs took 41–43 (D1249) — the thirteenth; 44 → 48 when 7G's milk, cheese and smoked goods took 44–47 (D1253) — the fourteenth.
        { "id": 54, "name": "pitch", "category": "Materials",   "source_name": "a tar seep",   "yield_per_tile": 5,  "stored_by": ["Warehouse"] }
      ]
    }
    """;

    private static SimConfig ConfigWithPitch() => SimConfigLoader.Parse(JsonWithPitch, "<modded>");

    /// <summary>
    /// ⛔ A crop must name an edible good — <b>a farm that grows tar is a different
    /// building</b> (D348).
    /// </summary>
    /// <remarks>
    /// This is the guard that caught the pitch collision while D348 was being written: pitch sat
    /// at id 9, wheat took 9, and the loader said *"crop 'wheat' yields pitch, which nobody can
    /// eat"*. Posed deliberately here so the sentence stays that plain.
    /// </remarks>
    [Fact]
    public void EveryCropNamesAnEdibleGoodWithAHome()
    {
        SimConfig config = ConfigWithPitch();

        SimConfig tarFarm = config with
        {
            Crops = new[] { new CropRow { Id = 1, Name = "tar", Yields = Pitch } },
        };

        SimConfigException refused = Assert.Throws<SimConfigException>(
            () => tarFarm.Validate());

        _output.WriteLine(refused.Message);
        Assert.Contains("nobody can eat", refused.Message, StringComparison.Ordinal);

        SimConfig bareGround = config with
        {
            Crops = new[] { new CropRow { Id = 0, Name = "nothing", Yields = Goods.Wheat } },
        };

        Assert.Throws<SimConfigException>(() => bareGround.Validate());
    }

    // -----------------------------------------------------------------
    //  It loads, and the sim knows what it is
    // -----------------------------------------------------------------

    [Fact]
    public void AModderCanAddAGoodInDataAlone()
    {
        SimConfig config = ConfigWithPitch();
        var catalog = new GoodsCatalog(config.GoodsCatalog);

        Assert.Equal(55, catalog.Count); // → 55 with 7H's six (D1255); → 49 with 7G's four (D1253); → 45 with 7F's three (D1249); → 42 with 7E's six (D1246); → 36 with the garden's five (7D, D1243); → 31 with rye (7D, D1241); → 30 with the fruit, honey, cider, perry and mead (7C, D1236); → 23 with wool and the wool coat (D1042); → 21 with herbs and remedy (D957); 12 → 14 with flour and bread (D522); → 15 with hay (D590); → 17 with clothing restated and the handcart (D678); → 18 with barley (D825); → 19 with ale (D836)

        // ⭐ Everything the sim used to answer with a switch, answered for a good no switch
        // has ever named.
        Assert.Equal("pitch", catalog.NameOf(Pitch));
        Assert.Equal("a tar seep", catalog.SourceNameOf(Pitch));
        Assert.Equal(5, catalog.YieldPerTileOf(Pitch));

        _output.WriteLine($"pitch: {catalog.NameOf(Pitch)} from {catalog.SourceNameOf(Pitch)}, "
            + $"{catalog.YieldPerTileOf(Pitch)} per tile");
    }

    [Fact]
    public void TheBuiltInSixAreUntouchedByAdditions()
    {
        var catalog = new GoodsCatalog(ConfigWithPitch().GoodsCatalog);

        // ⛔ Ids are appended, never renumbered — the rule every golden is pinned to. If adding
        // a good could shift `Goods.Produce` off id 0, every saved limit and every seed would
        // silently mean something else.
        Assert.Equal("forage", catalog.NameOf(Goods.Produce));
        Assert.Equal("logs", catalog.NameOf(Goods.Logs));
        Assert.Equal("iron", catalog.NameOf(Goods.Iron));
        Assert.Equal(12, catalog.YieldPerTileOf(Goods.Logs));
    }

    // -----------------------------------------------------------------
    //  A village can actually hold it
    // -----------------------------------------------------------------

    [Fact]
    public void AVillageCanStoreAGoodTheEnumHasNeverHeardOf()
    {
        SimWorld world = WorldWithPitch();

        // Every stockpile in the run is sized from the catalogue, so the seventh has a slot —
        // this is the six-good ceiling, gone.
        Assert.Equal(55, world.Households[0].Stockpile.Slots); // 49 until 7H's six (D1255), 45 until 7G's four (D1253), 42 until 7F's three (D1249), 36 until 7E's six (D1246), 31 until the garden's five (D1243), 30 until 7D's rye (D1241), 23 until 7C's fruit, honey and drinks (D1236), 21 until wool and the wool coat (D1042), 18 until ale (D836), 19 until herbs and remedy (D957)

        StoreBuilding warehouse = FindWarehouse(world);
        Assert.Equal(55, warehouse.Store.Slots); // 49 until 7H's six (D1255), 45 until 7G's four (D1253), 42 until 7F's three (D1249), 36 until 7E's six (D1246), 31 until the garden's five (D1243), 30 until 7D's rye (D1241), 23 until 7C's fruit, honey and drinks (D1236), 21 until wool and the wool coat (D1042), 18 until ale (D836), 19 until herbs and remedy (D957)

        // ⭐ The warehouse takes it because the ROW says so — `stored_by: ["Warehouse"]` — not because
        // anything in the sim was taught about pitch.
        Assert.True(warehouse.Accepts(Pitch), "the warehouse's row says it stores pitch");

        warehouse.Store.Receive(Pitch, 40);
        Assert.Equal(40, warehouse.Store[Pitch]);

        _output.WriteLine($"warehouse holds {warehouse.Store[Pitch]} pitch of {warehouse.Store.Slots} slots");
    }

    [Fact]
    public void AGranaryStillRefusesIt()
    {
        SimWorld world = WorldWithPitch();
        StoreBuilding granary = FindStore(world, StoreKind.Granary);

        // ⛔ The anti-vacuity half: if a new good went everywhere, `stored_by` would be
        // decoration. The granary's row-set does not include pitch, so it refuses — and this
        // is the assertion that would fail if `KindAccepts` quietly fell back to "yes".
        Assert.False(granary.Accepts(Pitch), "a granary is food, and only food");
        Assert.True(granary.Accepts(Goods.Produce));
    }

    // -----------------------------------------------------------------
    //  It is part of the world's identity
    // -----------------------------------------------------------------

    [Fact]
    public void TheSeventhGoodEntersTheStateHash()
    {
        SimWorld a = WorldWithPitch();
        SimWorld b = WorldWithPitch();

        Assert.Equal(StateHash.Compute(a), StateHash.Compute(b));

        // ⭐⭐ THE GUARD THAT MATTERS MOST IN THIS FILE. Before slice 1b the hash loops counted
        // to `Enum.GetValues<Goods>().Length`, so a village holding pitch would have hashed
        // *exactly as though it held none*. That is not a crash — it is two runs that read
        // identical and are not, which is the determinism failure this project treats as P0.
        FindWarehouse(a).Store.Receive(Pitch, 1);

        Assert.NotEqual(StateHash.Compute(a), StateHash.Compute(b));
    }

    /// <summary>
    /// ⭐⭐ A good <b>nobody holds</b> does not change the hash — so a catalogue may grow for free.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THIS WAS FALSE UNTIL 2026-09-03, AND IT COST FIVE GOLDENS TO NOTICE.</b>
    /// <c>MixStore</c> mixed every slot including the empty ones, so <b>adding <c>Meat</c> and
    /// <c>Leather</c> changed the hash of every village that had never seen either</b> — a
    /// fourteen-year-old valley with no hunter in it suddenly read as a different world.
    /// </para>
    /// <para>
    /// ⚠️ <b>It broke the rule written on every other control in the hash</b>: zones, stock
    /// limits, profession targets, ground stacks and pending piles are all sparse precisely so
    /// *a village that never uses a feature hashes byte-identically*. Stores were the last dense
    /// loop, and goods are the one catalogue expected to keep growing — Joe has already asked for
    /// *"different types of game meat"*, and **every one of them would have churned the goldens.**
    /// </para>
    /// <para>
    /// ⭐ The pair of guards below is what keeps the fix honest: an EMPTY slot must vanish, and a
    /// single unit in it must still show.
    /// </para>
    /// </remarks>
    [Fact]
    public void AGoodNobodyHoldsDoesNotChangeTheHash()
    {
        // ⚠️ THE SAME CATALOGUE PLUS ONE ROW — not the hand-written modded one. Comparing
        // against `ConfigWithPitch()` compares two DIFFERENT economies: that JSON restates every
        // built-in and its `stored_by` lists do not match the shipped rows, so the villages
        // diverge for reasons that have nothing to do with the extra good. **The claim is about
        // one added row and nothing else**, so the fixture's own catalogue is the base.
        SimConfig plain = VillageFixtures.Village;

        var grown = new GoodRow[plain.GoodsCatalog.Count + 1];
        for (int i = 0; i < plain.GoodsCatalog.Count; i++)
        {
            grown[i] = plain.GoodsCatalog[i];
        }

        grown[^1] = new GoodRow
        {
            Id = plain.GoodsCatalog.Count,
            Name = "pitch",
            SourceName = "a tar seep",
            Category = GoodCategory.Materials,
            StoredBy = new[] { StoreKind.Warehouse },
        };

        SimConfig withPitch = plain with { GoodsList = grown };

        SimLoop a = SimFactory.CreatePhase0(plain, new InMemoryLogSink());
        SimLoop b = SimFactory.CreatePhase0(withPitch, new InMemoryLogSink());

        _output.WriteLine(
            $"at tick 0: {StateHash.Compute(a.World):X16} against {StateHash.Compute(b.World):X16}");

        a.Step(plain.TicksPerYear * 4);
        b.Step(plain.TicksPerYear * 4);

        ulong without = StateHash.Compute(a.World);
        ulong with = StateHash.Compute(b.World);

        _output.WriteLine(
            $"four years in: without pitch in the catalogue {without:X16}, with it {with:X16} "
            + $"({a.World.Households[0].Stockpile.Slots} slots against "
            + $"{b.World.Households[0].Stockpile.Slots})");

        Assert.Equal(without, with);
    }

    [Fact]
    public void OneGrainOfPitchIsEnoughToShowUp()
    {
        // The smallest possible difference, because a hash that only notices large changes is
        // a hash with a blind spot rather than a hash.
        SimWorld before = WorldWithPitch();
        ulong empty = StateHash.Compute(before);

        FindWarehouse(before).Store.Receive(Pitch, 1);
        ulong withOne = StateHash.Compute(before);

        Assert.NotEqual(empty, withOne);
        _output.WriteLine($"{empty:X16} -> {withOne:X16} for a single unit");
    }

    // -----------------------------------------------------------------
    //  The player can have an opinion about it
    // -----------------------------------------------------------------

    [Fact]
    public void APlayerCanSetAStockLimitOnAModdedGood()
    {
        SimWorld world = WorldWithPitch();

        // ⭐ THE FOURTH CEILING, FOUND BY WRITING THIS TEST (D210). `StockLimits` sized itself
        // from `Enum.GetValues<Goods>()`, so a good above the built-in six had no slot: `IndexOf`
        // returned -1 and `Set` answered **false** — *the player sets a limit, the control reports
        // no change, and nothing anywhere says why.* Silent refusal is the worst of the three
        // possible failures, because there is nothing to read.
        Assert.Equal(55, world.StockLimits.Slots); // 49 until 7H's six (D1255), 45 until 7G's four (D1253), 42 until 7F's three (D1249), 36 until 7E's six (D1246), 31 until the garden's five (D1243), 30 until 7D's rye (D1241), 23 until 7C's fruit, honey and drinks (D1236), 21 until wool and the wool coat (D1042), 18 until ale (D836), 19 until herbs and remedy (D957)

        Assert.True(world.StockLimits.Set(Pitch, 120), "a modded good can be limited");
        Assert.Equal(120, world.StockLimits.For(Pitch));

        // And it is a limit like any other: met at the number, not before.
        Assert.False(world.StockLimits.IsMet(Pitch, 119));
        Assert.True(world.StockLimits.IsMet(Pitch, 120));
    }

    [Fact]
    public void ALimitOnAModdedGoodIsPartOfTheWorldsIdentity()
    {
        SimWorld a = WorldWithPitch();
        SimWorld b = WorldWithPitch();
        Assert.Equal(StateHash.Compute(a), StateHash.Compute(b));

        // Null is "no opinion" and mixes nothing; a number is an instruction and must be hashed.
        // With the enum as the bound this limit sat in a slot the hash never reached.
        a.StockLimits.Set(Pitch, 120);

        Assert.NotEqual(StateHash.Compute(a), StateHash.Compute(b));
    }

    // -----------------------------------------------------------------
    //  The validator catches what a modder gets wrong
    // -----------------------------------------------------------------

    [Fact]
    public void ACatalogueThatOmitsABuiltInIsRefusedAtLoad()
    {
        // ⛔ The economy names food directly, and every golden is pinned to these ids, so a
        // catalogue may ADD rows and may never drop one. Failing here, at load, with a
        // sentence, is the whole difference between a config error and a null reference deep
        // in the sim.
        string missingFood = """
        {
          "goods": [
            { "id": 1, "name": "logs", "category": "Materials", "stored_by": ["Warehouse"] }
          ]
        }
        """;

        SimConfigException error = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(missingFood, "<broken>"));

        Assert.Contains("missing id 0", error.Message);
        _output.WriteLine(error.Message);
    }

    [Fact]
    public void AGoodNoStoreWillTakeIsRefusedAtLoad()
    {
        string homeless = JsonWithPitch.Replace(
            """"source_name": "a tar seep",   "yield_per_tile": 5,  "stored_by": ["Warehouse"]"""",
            """"source_name": "a tar seep",   "yield_per_tile": 5,  "stored_by": []"""");

        SimConfigException error = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(homeless, "<broken>"));

        // A good nothing can hold would be produced and never put down — and the symptom, a
        // hauler that never completes an errand, reads as a pathfinding bug.
        Assert.Contains("pitch", error.Message);
        _output.WriteLine(error.Message);
    }

    /// <summary>W10 (D1042): only a coat is sewn, and a coat is at least a roof you wear — each refused at load, in a sentence.</summary>
    [Fact]
    public void ASewnFromOffACoatAndAColdCoatAreRefusedAtLoad()
    {
        string sewnPitch = JsonWithPitch.Replace(
            """"source_name": "a tar seep",   "yield_per_tile": 5,  "stored_by": ["Warehouse"]"""",
            """"source_name": "a tar seep",   "yield_per_tile": 5,  "stored_by": ["Warehouse"], "sewn_from": [{ "goods": "Wool", "amount": 3 }]"""");
        SimConfigException sewn = Assert.Throws<SimConfigException>(() => SimConfigLoader.Parse(sewnPitch, "<broken>"));
        Assert.Contains("sewn_from", sewn.Message, StringComparison.Ordinal);

        string cold = JsonWithPitch.Replace("\"coat_warmth\": 2", "\"coat_warmth\": 0");
        Assert.NotEqual(JsonWithPitch, cold);
        SimConfigException warmth = Assert.Throws<SimConfigException>(() => SimConfigLoader.Parse(cold, "<broken>"));
        Assert.Contains("coat_warmth", warmth.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoGoodsSharingAnIdAreRefusedAtLoad()
    {
        string duplicated = JsonWithPitch.Replace(
            """{ "id": 54, "name": "pitch",""",
            """{ "id": 5, "name": "pitch",""");

        SimConfigException error = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(duplicated, "<broken>"));

        // Ids are what a stockpile indexes by, so two goods sharing one share a counter.
        Assert.Contains("repeats id 5", error.Message);
        _output.WriteLine(error.Message);
    }

    // -----------------------------------------------------------------

    private static SimWorld WorldWithPitch()
    {
        // The modded goods list on top of the fixture's economy, so the village is a real one
        // rather than a bare config — it has households, stores and a founding site.
        SimConfig config = VillageFixtures.Village with
        {
            GoodsList = ConfigWithPitch().GoodsCatalog,
        };

        return SimFactory.CreatePhase0(config, new InMemoryLogSink(), 42UL).World;
    }

    private static StoreBuilding FindWarehouse(SimWorld world) => FindStore(world, StoreKind.Warehouse);

    private static StoreBuilding FindStore(SimWorld world, StoreKind kind)
    {
        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            if (world.StoreBuildings[i].Kind == kind)
            {
                return world.StoreBuildings[i];
            }
        }

        throw new System.InvalidOperationException($"No {kind} in this village.");
    }
}

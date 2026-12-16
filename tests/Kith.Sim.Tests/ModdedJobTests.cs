using Kith.Sim.Config;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐⭐ Slice 2 of <c>jobs-catalog.md</c> — <b>proving a modder can add a trade</b>.
/// </summary>
/// <remarks>
/// <para>
/// The shape <see cref="ModdedGoodTests"/> established, one enum over: a seventh trade defined in
/// <b>real JSON</b>, parsed by the shipping loader, and driven through the things a trade touches.
/// <b>Constructing <see cref="JobRow"/> objects in C# would prove the sim can hold seven trades;
/// only this proves a modder editing a data file can add one.</b>
/// </para>
/// <para>
/// <b>⛔ NO NEW TRADE SHIPS INTO THE GAME.</b> The fisherman exists only here. Adding one to the
/// shipped catalogue would be inventing content under cover of an infrastructure slice — and
/// `professions.md` has a fisher on its list with a spec of its own to be written.
/// </para>
/// </remarks>
public sealed class ModdedJobTests
{
    private readonly ITestOutputHelper _output;

    public ModdedJobTests(ITestOutputHelper output) => _output = output;

    /// <summary>The modder's own trade — <b>an id the enum has no name for</b>.</summary>
    /// <remarks>
    /// ⚠️ 6 → 7 when fishing shipped (2026-09-02). `JobKind.Boatman` exists now, and this
    /// alias's whole job is to be a trade the enum cannot name.
    /// </remarks>
    // ⚠️ 8, not 7 — `JobKind.Hunter` took 7 when hunting shipped. The modder's trade has to
    // sit ABOVE every built-in or it is not testing what this file claims to test.
    // ⚠️ 11 since the miner took 10 (D449) — the fifth move, for the fifth reason.
    // ⚠️ 13 since the miller and the baker took 11 and 12 (D522) — the sixth.
    // ⚠️ 15 since the herdsman and the merchant took 13 and 14 (D590) — the seventh; 16 since the tailor took 15 (D661).
    private static JobKind Boatman => (JobKind)30; // 26 until the sawyer, the mason, the clay digger and the potter took 26–29 (7H, D1255); 24 until the dairy hand and the smoker took 24 and 25 (7G, D1253); 23 until the beekeeper took it (7C, D1236); 22 until the priest took it (7B, D1231); 21 until the herbalist took it (D957); 20 until the groundskeeper took it (D908); 17 until the teacher took it (D755); 18 until the brewer and the tavern keeper (D836).

    /// <summary>
    /// A catalogue with a seventh trade, written the way a modder would write it.
    /// </summary>
    /// <remarks>
    /// The six built-ins are restated because a <c>jobs</c> array <b>replaces</b> the list rather
    /// than appending to it — the wholesale-replacement rule <c>goods</c>, <c>skills</c> and
    /// <c>household_names</c> all follow, and the validator refuses a catalogue missing a built-in
    /// id so it cannot be got half-right.
    /// </remarks>
    private static string JsonWithBoatman => """
    {
      "jobs": [
        { "id": 0, "name": "forager",    "plural": "foragers",    "doing": "gathering",          "works_at": "GathererHut" },
        { "id": 1, "name": "forester",   "plural": "foresters",   "doing": "felling timber",     "works_at": "ForesterHut",   "limited_by": "Logs" },
        { "id": 2, "name": "woodcutter", "plural": "woodcutters", "doing": "splitting firewood", "works_at": "WoodcutterHut", "limited_by": "Firewood" },
        { "id": 3, "name": "marketer",   "plural": "traders",     "doing": "the market",         "works_at": "Market" },
        { "id": 4, "name": "builder",    "plural": "builders",    "doing": "building",           "works_at": "BuilderHut" },
        { "id": 5, "name": "farmer",     "plural": "farmers",     "doing": "farming",            "works_at": "Farmhouse",     "also_works_at": [ "Orchard" ], "limited_by": "Produce" },

        { "id": 6, "name": "fisher",     "plural": "fishers",     "doing": "fishing",            "works_at": "FishingHut",    "limited_by": "Fish" },
        { "id": 7, "name": "hunter",     "plural": "hunters",     "doing": "hunting",            "works_at": "HunterLodge",   "limited_by": "Meat", "uses_tool": true },
        { "id": 8, "name": "smith",      "plural": "smiths",      "doing": "forging tools",      "works_at": "Smithy",        "limited_by": "Tools", "uses_tool": true },
        { "id": 9, "name": "quarrier",   "plural": "quarriers",   "doing": "cutting stone",      "works_at": "Quarry",        "limited_by": "Stone", "uses_tool": true },
        { "id": 10, "name": "miner",     "plural": "miners",      "doing": "digging iron",       "works_at": "Mine",          "limited_by": "Iron", "uses_tool": true },
        { "id": 11, "name": "miller",    "plural": "millers",     "doing": "grinding wheat",     "works_at": "Mill",          "limited_by": "Flour", "uses_tool": true },
        { "id": 12, "name": "baker",     "plural": "bakers",      "doing": "baking bread",       "works_at": "Bakery",        "limited_by": "Bread", "uses_tool": true },
        { "id": 13, "name": "herdsman",  "plural": "herdsmen",    "doing": "keeping the herd",   "works_at": "Barn",          "limited_by": "Hay" },
        { "id": 14, "name": "merchant",  "plural": "merchants",   "doing": "trading at the post", "works_at": "TradingPost" },
        { "id": 15, "name": "tailor",    "plural": "tailors",     "doing": "sewing coats",       "works_at": "TailorShop",    "limited_by": "Clothing", "uses_tool": true },
        { "id": 16, "name": "carpenter", "plural": "carpenters",  "doing": "making handcarts",   "works_at": "Workshop",      "limited_by": "Handcart", "uses_tool": true },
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

        // The modder's own trade. Nothing in the sim has ever heard of it.
        //
        // ⚠️ IT MOVED 6 → 7 WHEN FISHING SHIPPED (2026-09-02) AND 8 → 9 WHEN THE SMITH DID
        // (2026-09-18, D391) AND 9 → 10 WHEN THE QUARRIER DID (D434) AND 10 → 11 WHEN THE MINER DID (D449) AND 11 → 13 WHEN THE MILLER AND THE BAKER DID (D522) AND 15 → 16 WHEN THE TAILOR DID (D661) AND 16 → 17 WHEN THE CARPENTER DID (D678) AND 20 → 21 WHEN THE GROUNDSKEEPER DID (D908), and that is the point rather than an inconvenience: this row exists
        // to be an id the enum cannot name, and 6 stopped being one the day `JobKind.Boatman`
        // existed. **The example mod was a fisherman; the game grew one.** Renamed too — two
        // trades called "fisher" is a failure message nobody can read.
        // 17 → 18 when the teacher shipped (D755); 18 → 20 when the brewer and the tavern keeper did (D836).
        // 21 → 22 when the herbalist shipped (D957).
        { "id": 30, "name": "boatman",   "plural": "boatmen",     "doing": "at the water",       "limited_by": "Produce" }
      ]
    }
    """;

    private static SimConfig ConfigWithBoatman() =>
        SimConfigLoader.Parse(JsonWithBoatman, "<modded>");

    // -----------------------------------------------------------------

    [Fact]
    public void AModderCanAddATradeInDataAlone()
    {
        var catalog = new JobsCatalog(ConfigWithBoatman().JobsCatalog);

        // 7 → 8 when the built-in fisher shipped (2026-09-02); 9 → 10 for the smith (D391); → 11
        // for the quarrier (D434); → 12 for the miner (D449); → 14 for the miller and the baker (D522); → 16 for the herdsman and the trader (D590);
        // → 17 for the tailor (D661); → 18 for the carpenter (D678).
        Assert.Equal(31, catalog.Count); // → 31 with 7H's four (D1255); → 27 with the dairy hand and the smoker (7G, D1253); → 25 with the beekeeper (7C, D1236); → 24 with the priest (7B, D1231); → 19 with the teacher (D755); → 21 with the brewer and the tavern keeper (D836); → 22 with the groundskeeper (D908); → 23 with the herbalist (D957)

        // ⭐ Everything the sim used to answer with a switch, answered for a trade no switch has
        // ever named.
        Assert.Equal("boatman", catalog.NameOf(Boatman));
        Assert.Equal("boatmen", catalog.PluralOf(Boatman));
        Assert.Equal("at the water", catalog.DoingOf(Boatman));

        _output.WriteLine($"{catalog.NameOf(Boatman)} / {catalog.PluralOf(Boatman)} — "
            + $"{catalog.DoingOf(Boatman)}");
    }

    [Fact]
    public void ATradeMayHaveNoWorkplaceAtAll()
    {
        var catalog = new JobsCatalog(ConfigWithBoatman().JobsCatalog);

        // ⭐ Legal and deliberate. A laborer is already *"the villagers no job currently wants"*
        // (D66) — a trade with no building of its own is a shape this game already has, so a
        // modder is not forced to invent one.
        Assert.Null(catalog.WorksAt(Boatman));
        Assert.Equal(BuildingKind.Farmhouse, catalog.WorksAt(JobKind.Farmer));
    }

    [Fact]
    public void TheBuiltInSixAreUntouchedByAdditions()
    {
        var catalog = new JobsCatalog(ConfigWithBoatman().JobsCatalog);

        // ⛔ Ids are appended, never renumbered — every golden and every saved staffing figure is
        // pinned to them.
        Assert.Equal("forager", catalog.NameOf(JobKind.Forager));
        Assert.Equal("farmer", catalog.NameOf(JobKind.Farmer));

        // ⭐ And the split that must NOT be settled by accident (D188): the marketer is "traders"
        // to the staffing panel and "marketer" on the roster. Both words survive the round trip.
        Assert.Equal("marketer", catalog.NameOf(JobKind.Marketer));
        Assert.Equal("traders", catalog.PluralOf(JobKind.Marketer));
    }

    /// <summary>
    /// ⭐⭐ The id is the contract; the order of the lines in the file is not.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THIS TEST EXISTS BECAUSE THE OTHERS WERE GREEN AND BLIND, AND A RED CHECK FOUND IT.</b>
    /// Breaking <c>JobsCatalog</c> to place rows by <em>file position</em> instead of by their
    /// stated id left <b>every one of the other guards passing</b> — because the catalogue above
    /// happens to list its rows in id order, so the two are indistinguishable.
    /// </para>
    /// <para>
    /// <b>That is D157's finding for the third time:</b> a guard whose fixture makes the bug
    /// impossible reports a number that is true and proves nothing. <em>The only way to test
    /// "position is not the contract" is with a file whose positions disagree with its ids.</em>
    /// </para>
    /// </remarks>
    [Fact]
    public void ReorderingTheFileDoesNotReinterpretTheTrades()
    {
        // The same seven trades, listed backwards. A modder who sorts their file alphabetically,
        // or appends where it reads best, must get the same village.
        string shuffled = """
        {
          "jobs": [
            { "id": 6, "name": "fisher",     "plural": "fishers",     "doing": "fishing", "works_at": "FishingHut", "limited_by": "Fish" },
            { "id": 7, "name": "hunter",     "plural": "hunters",     "doing": "hunting", "works_at": "HunterLodge", "limited_by": "Meat" },
            { "id": 30, "name": "boatman",   "plural": "boatmen",     "doing": "at the water" },
            { "id": 15, "name": "tailor",    "plural": "tailors",     "doing": "sewing coats",   "works_at": "TailorShop", "limited_by": "Clothing" },
            { "id": 16, "name": "carpenter", "plural": "carpenters",  "doing": "making handcarts", "works_at": "Workshop", "limited_by": "Handcart" },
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
            { "id": 12, "name": "baker",     "plural": "bakers",      "doing": "baking bread",   "works_at": "Bakery", "limited_by": "Bread" },
            { "id": 13, "name": "herdsman",  "plural": "herdsmen",    "doing": "keeping the herd",   "works_at": "Barn",          "limited_by": "Hay" },
            { "id": 14, "name": "merchant",  "plural": "merchants",   "doing": "trading at the post", "works_at": "TradingPost" },
            { "id": 11, "name": "miller",    "plural": "millers",     "doing": "grinding wheat", "works_at": "Mill",   "limited_by": "Flour" },
            { "id": 10, "name": "miner",     "plural": "miners",      "doing": "digging iron",  "works_at": "Mine",   "limited_by": "Iron" },
            { "id": 9, "name": "quarrier",   "plural": "quarriers",   "doing": "cutting stone", "works_at": "Quarry", "limited_by": "Stone" },
            { "id": 8, "name": "smith",      "plural": "smiths",      "doing": "forging tools", "works_at": "Smithy", "limited_by": "Tools" },
            { "id": 5, "name": "farmer",     "plural": "farmers",     "doing": "farming",            "works_at": "Farmhouse",     "also_works_at": [ "Orchard" ], "limited_by": "Produce" },
            { "id": 4, "name": "builder",    "plural": "builders",    "doing": "building",           "works_at": "BuilderHut" },
            { "id": 3, "name": "marketer",   "plural": "traders",     "doing": "the market",         "works_at": "Market" },
            { "id": 2, "name": "woodcutter", "plural": "woodcutters", "doing": "splitting firewood", "works_at": "WoodcutterHut", "limited_by": "Firewood" },
            { "id": 1, "name": "forester",   "plural": "foresters",   "doing": "felling timber",     "works_at": "ForesterHut",   "limited_by": "Logs" },
            { "id": 0, "name": "forager",    "plural": "foragers",    "doing": "gathering",          "works_at": "GathererHut" }
          ]
        }
        """;

        var catalog = new JobsCatalog(SimConfigLoader.Parse(shuffled, "<shuffled>").JobsCatalog);

        // ⛔ If position won, `Goods.Forager` would read "boatman" here — a village whose every
        // trade quietly means something else, with nothing to see and nothing thrown.
        Assert.Equal("forager", catalog.NameOf(JobKind.Forager));
        Assert.Equal("forester", catalog.NameOf(JobKind.Forester));
        Assert.Equal("farmer", catalog.NameOf(JobKind.Farmer));
        Assert.Equal("boatman", catalog.NameOf(Boatman));

        // And the cross-references survive with them, not just the names.
        Assert.Equal(BuildingKind.GathererHut, catalog.WorksAt(JobKind.Forager));
        Assert.Equal(Goods.Firewood, catalog.LimitedBy(JobKind.Woodcutter));

        _output.WriteLine($"backwards file, forager still reads: {catalog.NameOf(JobKind.Forager)}");
    }

    // -----------------------------------------------------------------
    //  The quota has room for it
    // -----------------------------------------------------------------

    [Fact]
    public void TheQuotaHasASlotForATradeTheEnumHasNeverHeardOf()
    {
        // ⭐ Six named fields could never grow. The quota is an array sized to the catalogue, so
        // a seventh trade has somewhere to be counted.
        var quota = new LabourQuota(
            hands: 8, mouths: 10, foragersToFeedEveryone: 2,
            foragers: 2, foresters: 1, woodcutters: 1, marketers: 1, builders: 1, farmers: 2,
            slots: 7);

        // The built-ins' count since the herbalist (D957) — twenty-two (twenty-one since the groundskeeper, D908; twenty since the
        // brewer and the tavern keeper, D836; eighteen since the teacher, D755); the seven asked for is fewer.
        Assert.Equal(30, quota.Slots); // thirty since 7H's four (D1255); twenty-six since the dairy hand and the smoker (7G, D1253); twenty-four since the beekeeper (7C, D1236); twenty-three since the priest (7B, D1231)

        // The built-ins still read exactly as they did, through the named readers.
        Assert.Equal(2, quota.Foragers);
        Assert.Equal(2, quota.Farmers);
        Assert.Equal(1, quota.Marketers);

        // And the seventh reads zero rather than throwing — the village simply has no opinion
        // about it yet.
        Assert.Equal(0, quota.For(Boatman));
    }

    [Fact]
    public void AskingAboutATradeWithNoSlotIsZeroRatherThanACrash()
    {
        var quota = new LabourQuota(
            hands: 4, mouths: 4, foragersToFeedEveryone: 1,
            foragers: 1, foresters: 1, woodcutters: 1);

        // ⚠️ The old switch's default arm said zero for an unknown trade, and the index says the
        // same. *The village wants nobody on a trade it has never heard of* is the honest answer,
        // and it must not become an exception thrown from inside the allocator.
        Assert.Equal(0, quota.For((JobKind)42));
    }

    // -----------------------------------------------------------------
    //  The validator catches what a modder gets wrong
    // -----------------------------------------------------------------

    [Fact]
    public void ACatalogueThatOmitsABuiltInIsRefusedAtLoad()
    {
        string missingForager = """
        {
          "jobs": [
            { "id": 1, "name": "forester", "plural": "foresters", "doing": "felling timber" }
          ]
        }
        """;

        SimConfigException error = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(missingForager, "<broken>"));

        Assert.Contains("missing id 0", error.Message);
        _output.WriteLine(error.Message);
    }

    [Fact]
    public void ATradeWithNoPluralIsRefusedAtLoad()
    {
        string noPlural = JsonWithBoatman.Replace(
            """fisher",     "plural": "fishers",""",
            """fisher",     "plural": "",""");

        SimConfigException error = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(noPlural, "<broken>"));

        // ⭐ Both words are required precisely because they are allowed to differ (D188). A row
        // that gives only one of them would force the sim to invent the other, which is how a
        // vocabulary split gets settled by accident.
        Assert.Contains("name and a plural", error.Message);
        _output.WriteLine(error.Message);
    }

    [Fact]
    public void TwoTradesSharingAnIdAreRefusedAtLoad()
    {
        string duplicated = JsonWithBoatman.Replace(
            """{ "id": 6, "name": "fisher",""",
            """{ "id": 5, "name": "fisher",""");

        SimConfigException error = Assert.Throws<SimConfigException>(
            () => SimConfigLoader.Parse(duplicated, "<broken>"));

        // Ids are what a staffing figure is stored and hashed under, so two trades sharing one
        // would share a quota.
        Assert.Contains("repeats id 5", error.Message);
        _output.WriteLine(error.Message);
    }
}

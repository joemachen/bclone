using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ THE BUILD CARD (`specs/build-cards.md`, D970–D971): what a building on the bar says before it is put down — its cost,
/// its rules, its sentence — read out of the sim, so a guard can read it too (D966's lesson).
/// </summary>
/// <remarks>
/// ⛔ The card's red sentence while a building is held is <b>the sim's own refusal</b>: <see cref="SimWorld.WhyThisRuleRefuses"/>
/// and <c>CanBuildAt</c> return it from the same method, and the guards below hold them word for word.
/// </remarks>
public sealed class BuildCardTests
{
    private readonly ITestOutputHelper _output;

    public BuildCardTests(ITestOutputHelper output) => _output = output;

    private static SimWorld World(SimConfig? config = null) =>
        SimFactory.CreatePhase0(config ?? VillageFixtures.Village, new InMemoryLogSink()).World;

    /// <summary>The rows the bar shows: every building but the pasture fence, which is put up from its barn's card.</summary>
    private static IEnumerable<BuildingRow> BarRows(SimConfig config) =>
        config.BuildingRows.Where(r => !r.EnclosesPasture && !r.Retired); // a retired row is on no bar (D1232, the medium cemetery)

    // ---------------------------------------------------------------
    //  § The cost
    // ---------------------------------------------------------------

    [Fact]
    public void EveryBuildingOnTheBarHasItsCardWithItsOwnNameAndCost()
    {
        SimConfig config = ShippedConfig.Load();
        SimWorld world = World(config);
        foreach (BuildingRow row in BarRows(config))
        {
            BuildCard card = world.BuildCardOf((BuildingKind)row.Id);
            Assert.Equal(row.Name, card.Name);
            Assert.Equal(row.Materials, card.Cost);
            Assert.False(card.Gift, $"{row.Name} reads as a gift at the founding");
        }
    }

    [Fact]
    public void ABridgeIsPricedATileAndAStockpileIsFree()
    {
        SimWorld world = World();
        Assert.Equal("a tile", world.BuildCardOf(BuildingKind.Bridge).CostEach);
        Assert.Equal("a tile", world.BuildCardOf(BuildingKind.StoneBridge).CostEach);
        Assert.Null(world.BuildCardOf(BuildingKind.Granary).CostEach);
        Assert.Empty(world.BuildCardOf(BuildingKind.Pile).Cost);
        Assert.Empty(world.BuildCardOf(BuildingKind.BuilderHut).Cost);
        Assert.NotEmpty(world.BuildCardOf(BuildingKind.Granary).Cost);
    }

    /// <summary>A gift owed reads free on its card, and only on the building it is for; spent, the price is back.</summary>
    [Fact]
    public void AGiftOwedReadsFreeOnlyOnItsOwnCardAndGoesWhenSpent()
    {
        SimWorld world = World();
        world.ATownHallIsOwed = true;
        world.AFreeLibraryIsOwed = true;
        Assert.True(world.BuildCardOf(BuildingKind.TownHall).Gift);
        Assert.True(world.BuildCardOf(BuildingKind.Library).Gift);
        Assert.False(world.BuildCardOf(BuildingKind.GreatLibrary).Gift); // the library's gift is not the great library's
        Assert.False(world.BuildCardOf(BuildingKind.Granary).Gift);

        world.ATownHallIsOwed = false;
        world.AFreeLibraryIsOwed = false;
        world.AFreeSmithyIsOwed = true;
        world.AFreeCemeteryIsOwed = true;
        world.AFreeGreatLibraryIsOwed = true;
        Assert.False(world.BuildCardOf(BuildingKind.TownHall).Gift);
        Assert.True(world.BuildCardOf(BuildingKind.Smithy).Gift);
        Assert.True(world.BuildCardOf(BuildingKind.CemeterySmall).Gift);
        Assert.False(world.BuildCardOf(BuildingKind.CemeteryMedium).Gift); // the first is free, not every size
        Assert.True(world.BuildCardOf(BuildingKind.GreatLibrary).Gift);
    }

    // ---------------------------------------------------------------
    //  § The rules
    // ---------------------------------------------------------------

    [Fact]
    public void TheHardRulesComeFromTheRowAndNothingElseHasOne()
    {
        SimConfig config = ShippedConfig.Load();
        SimWorld world = World(config);
        var expected = new Dictionary<BuildingKind, CardRule[]>
        {
            [BuildingKind.FishingHut] = new[] { CardRule.MustTouch },
            [BuildingKind.TradingPost] = new[] { CardRule.MustTouch },
            [BuildingKind.ClayPit] = new[] { CardRule.MustTouch }, // dug from a bank (7H, D1255)
            [BuildingKind.Quarry] = new[] { CardRule.MustBeNear },
            [BuildingKind.Mine] = new[] { CardRule.MustBeNear },
            [BuildingKind.HunterLodge] = new[] { CardRule.Hunts },
            [BuildingKind.TownHall] = new[] { CardRule.OnlyOne },
            [BuildingKind.GreatLibrary] = new[] { CardRule.OnlyOne },
            [BuildingKind.Fountain] = new[] { CardRule.OnlyOne },
            [BuildingKind.ShiningRock] = new[] { CardRule.OnlyOne },
        };

        foreach (BuildingRow row in BarRows(config))
        {
            var kind = (BuildingKind)row.Id;
            CardRule[] hard = world.BuildCardOf(kind).Rules.Where(r => r.Hard).Select(r => r.Rule).ToArray();
            Assert.Equal(expected.TryGetValue(kind, out CardRule[]? want) ? want : Array.Empty<CardRule>(), hard);
        }

        Assert.Equal("Must stand against water", world.BuildCardOf(BuildingKind.FishingHut).Rules[0].Text);
        Assert.Equal($"Needs woods within {config.HuntingRadius} tiles", world.BuildCardOf(BuildingKind.HunterLodge).Rules[0].Text);
        Assert.Equal($"Must stand within {config.FaceReachTiles} tiles of stone", world.BuildCardOf(BuildingKind.Quarry).Rules[0].Text);
        Assert.Equal($"Must stand within {config.FaceReachTiles} tiles of an iron seam", world.BuildCardOf(BuildingKind.Mine).Rules[0].Text);
        Assert.Equal("Only one in the village", world.BuildCardOf(BuildingKind.TownHall).Rules[0].Text);
    }

    /// <summary>A soft line is a fact with the config's own number — and moves when the number does.</summary>
    [Fact]
    public void TheSoftLinesCarryTheConfigsOwnNumbers()
    {
        SimConfig config = VillageFixtures.Village with
        {
            TavernReachTiles = 17, LibraryReachTiles = 13, HomeWellReachTiles = 9, GathererHutRingTiles = 7,
        };
        SimWorld world = World(config);

        Assert.Equal("Gathers within 7 tiles", Soft(world, BuildingKind.GathererHut, CardRule.Gathers));
        Assert.Equal("Gathers within 7 tiles", Soft(world, BuildingKind.HerbalistsHut, CardRule.Gathers));
        Assert.Equal("Serves homes within 17 tiles' walk", Soft(world, BuildingKind.Tavern, CardRule.Serves));
        Assert.Equal("Lends paper to homes within 13 tiles' walk", Soft(world, BuildingKind.Library, CardRule.Lends));
        Assert.Equal("Lends paper to homes within 13 tiles' walk", Soft(world, BuildingKind.GreatLibrary, CardRule.Lends));
        Assert.Equal("Homes within 9 tiles draw water here", Soft(world, BuildingKind.Well, CardRule.Water));

        // ⭐ The well's three jobs (D1099): once dry years can come, the fields and the fires on the same line — one number when
        // the two reaches agree, as they ship, both when they part.
        SimWorld dry = World(config with { DroughtAfterHarvests = 3, HomeWellReachTiles = 12, DroughtWellReachTiles = 12 });
        Assert.Equal("Within 12 tiles: homes draw water here, and in a dry year fields ripen whole and a fire is put out",
            Soft(dry, BuildingKind.Well, CardRule.Water));
        SimWorld parted = World(config with { DroughtAfterHarvests = 3, DroughtWellReachTiles = 5 });
        Assert.Equal("Homes within 9 tiles draw water here; in a dry year, fields within 5 ripen whole and a fire is put out",
            Soft(parted, BuildingKind.Well, CardRule.Water));

        // And a building with no reach has no soft line.
        Assert.DoesNotContain(world.BuildCardOf(BuildingKind.Farmhouse).Rules, r => !r.Hard);
        Assert.DoesNotContain(world.BuildCardOf(BuildingKind.Granary).Rules, r => !r.Hard);

        static string Soft(SimWorld world, BuildingKind kind, CardRule rule) =>
            Assert.Single(world.BuildCardOf(kind).Rules, r => r.Rule == rule && !r.Hard).Text;
    }

    /// <summary>⛔ Facts, never advice (Joe's distance warning, 2026-09-02): every soft line carries a number and no nag.</summary>
    [Fact]
    public void NoSoftLineIsAdvice()
    {
        SimConfig config = ShippedConfig.Load();
        SimWorld world = World(config);
        string[] nags = { "best", "should", "near ", "try", "ideal", "consider", "better", "recommend" };
        int soft = 0;
        foreach (BuildingRow row in BarRows(config))
        {
            foreach (BuildCardRule line in world.BuildCardOf((BuildingKind)row.Id).Rules.Where(r => !r.Hard))
            {
                soft++;
                Assert.True(line.Text.Any(char.IsDigit), $"{row.Name}: \"{line.Text}\" has no number");
                foreach (string nag in nags)
                {
                    Assert.DoesNotContain(nag, line.Text, System.StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        Assert.True(soft >= 6, $"only {soft} soft lines — the guard reads too little to mean anything");
    }

    // ---------------------------------------------------------------
    //  § The held check: the sim's own refusal, word for word
    // ---------------------------------------------------------------

    [Fact]
    public void AFishingHutInAMeadowIsRefusedOnItsCardInCanBuildAtsWords()
    {
        SimWorld world = World();
        GridPos bank = FishingTests.ABankTile(world);
        Assert.Null(world.WhyThisRuleRefuses(BuildingKind.FishingHut, CardRule.MustTouch, world.AnchorOn(BuildingKind.FishingHut, bank), Angle.Zero));

        GridPos meadow = FindWhere(world, at => world.CanBuildAt(BuildingKind.Granary, at).Allowed
            && world.CanBuildAt(BuildingKind.FishingHut, at).Reason.Contains("stand against", System.StringComparison.Ordinal));
        Point where = world.AnchorOn(BuildingKind.FishingHut, meadow);
        string? onTheCard = world.WhyThisRuleRefuses(BuildingKind.FishingHut, CardRule.MustTouch, where, Angle.Zero);
        _output.WriteLine(onTheCard);
        Assert.Equal(world.CanBuildAt(BuildingKind.FishingHut, where).Reason, onTheCard);
    }

    [Fact]
    public void ALodgeWithNoTreeInReachIsRefusedOnItsCardInCanBuildAtsWords()
    {
        SimWorld world = World(VillageFixtures.Village with { HuntingRadius = 2 });
        GridPos open = FindWhere(world, at => world.CanBuildAt(BuildingKind.HunterLodge, at).Reason.Contains("needs woods", System.StringComparison.Ordinal));
        Point where = world.AnchorOn(BuildingKind.HunterLodge, open);
        Assert.Equal(world.CanBuildAt(BuildingKind.HunterLodge, where).Reason, world.WhyThisRuleRefuses(BuildingKind.HunterLodge, CardRule.Hunts, where, Angle.Zero));

        GridPos woods = FindWhere(world, at => world.CanBuildAt(BuildingKind.HunterLodge, at).Allowed);
        Assert.Null(world.WhyThisRuleRefuses(BuildingKind.HunterLodge, CardRule.Hunts, world.AnchorOn(BuildingKind.HunterLodge, woods), Angle.Zero));
    }

    [Fact]
    public void AQuarryFarFromStoneIsRefusedOnItsCardInCanBuildAtsWords()
    {
        SimWorld world = World();
        GridPos far = FindWhere(world, at => world.CanBuildAt(BuildingKind.Quarry, at).Reason.Contains("has to stand near", System.StringComparison.Ordinal));
        Point where = world.AnchorOn(BuildingKind.Quarry, far);
        string? onTheCard = world.WhyThisRuleRefuses(BuildingKind.Quarry, CardRule.MustBeNear, where, Angle.Zero);
        _output.WriteLine(onTheCard);
        Assert.Equal(world.CanBuildAt(BuildingKind.Quarry, where).Reason, onTheCard);
    }

    [Fact]
    public void ASecondTownHallIsRefusedOnItsCardInCanBuildAtsWords()
    {
        SimWorld world = World();
        GridPos spot = FindWhere(world, at => world.CanBuildAt(BuildingKind.TownHall, at).Allowed);
        Point where = world.AnchorOn(BuildingKind.TownHall, spot);
        Assert.Null(world.WhyThisRuleRefuses(BuildingKind.TownHall, CardRule.OnlyOne, where, Angle.Zero));

        world.TownHall = new TownHall { Position = world.AnchorOn(BuildingKind.TownHall, world.Map.FoundingSite), Name = "town hall", RaisedAtTick = 0 };
        string? onTheCard = world.WhyThisRuleRefuses(BuildingKind.TownHall, CardRule.OnlyOne, where, Angle.Zero);
        _output.WriteLine(onTheCard);
        Assert.NotNull(onTheCard);
        Assert.Equal(world.CanBuildAt(BuildingKind.TownHall, where).Reason, onTheCard);
    }

    /// <summary>A rule asks only itself: a soft line, or a rule the row does not have, never refuses.</summary>
    [Fact]
    public void ARuleTheRowDoesNotHaveNeverRefuses()
    {
        SimWorld world = World();
        GridPos meadow = FindWhere(world, at => world.CanBuildAt(BuildingKind.Granary, at).Allowed);
        Point where = world.AnchorOn(BuildingKind.Granary, meadow);
        foreach (CardRule rule in System.Enum.GetValues<CardRule>())
        {
            Assert.Null(world.WhyThisRuleRefuses(BuildingKind.Granary, rule, where, Angle.Zero));
        }
    }

    // ---------------------------------------------------------------
    //  § The sentence
    // ---------------------------------------------------------------

    /// <summary>The five Food sentences are Joe's words exactly (`build-cards-art.md §4`, *"fine as drafted"*).</summary>
    [Fact]
    public void TheFiveFoodSentencesAreJoesWords()
    {
        SimWorld world = World(ShippedConfig.Load());
        Assert.Equal("Foragers walk the land around it for berries, roots and greens, and carry them home to the stores.",
            world.BuildCardOf(BuildingKind.GathererHut).Description);
        Assert.Equal("The farmer sows the fields you paint beside it in spring, and reaps them in autumn.",
            world.BuildCardOf(BuildingKind.Farmhouse).Description);
        Assert.Equal("Fishers work the water off its jetty, and the catch changes with the water and the season.",
            world.BuildCardOf(BuildingKind.FishingHut).Description);
        Assert.Equal("Hunters bring home meat and hides from the woods around it; game hunted hard grows scarce, and comes back when left alone.",
            world.BuildCardOf(BuildingKind.HunterLodge).Description);
        Assert.Equal("The brewer turns barley into ale, for the tavern to pour.", world.BuildCardOf(BuildingKind.Brewery).Description);
    }

    /// <summary>⛔ No number in a shipped sentence — it would go false the day the data changes. One sentence each.</summary>
    [Fact]
    public void EveryShippedSentenceIsOneSentenceWithNoNumber()
    {
        SimConfig config = ShippedConfig.Load();
        int written = 0;
        foreach (BuildingRow row in BarRows(config))
        {
            if (row.Description.Length == 0)
            {
                continue;
            }

            written++;
            Assert.DoesNotContain(row.Description, char.IsDigit);
            Assert.EndsWith(".", row.Description, System.StringComparison.Ordinal);
            Assert.True(char.IsUpper(row.Description[0]), $"{row.Name}: \"{row.Description}\"");
            Assert.Equal(1, row.Description.Count(c => c == '.'));
        }

        Assert.True(written >= 5, $"only {written} rows carry a sentence");
    }

    /// <summary>Every building on the bar says what it does — Joe's five and his yes on the other 32 (D972, *"Yes, as drafted"*).</summary>
    [Fact]
    public void EveryBuildingOnTheBarHasItsSentence()
    {
        SimConfig config = ShippedConfig.Load();
        string[] without = BarRows(config).Where(r => r.Description.Length == 0).Select(r => r.Name).ToArray();
        Assert.True(without.Length == 0, $"no sentence: {string.Join(", ", without)}");
        Assert.Equal(52, BarRows(config).Count()); // 51 until the holding pen (D1344); 47 until 7H's four (D1255); 45 until the creamery and the smokehouse (7G, D1253); 43 until the orchard and the apiary (7C, D1236); 44 until the medium cemetery was retired (D1232); 42 until the chapel and the church (7B, D1231); 40 until the fountain and the Shining Rock (W12, D1115); 37 until the infirmary (D984); 38 until the two roads (W9, D1026) — their sentences assumed overnight
    }

    /// <summary>A modder's row states its own sentence in the data; one without it loads as before, with none.</summary>
    [Fact]
    public void ADescriptionIsReadFromARowsData()
    {
        string json = """{ "id": 3, "name": "woodcutter's hut", "description": "A modder's words." }""";
        BuildingRow row = System.Text.Json.JsonSerializer.Deserialize<BuildingRow>(json)!;
        Assert.Equal("A modder's words.", row.Description);
        Assert.Equal(string.Empty, System.Text.Json.JsonSerializer.Deserialize<BuildingRow>("""{ "id": 3 }""")!.Description);
    }

    private static GridPos FindWhere(SimWorld world, System.Func<GridPos, bool> wanted)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 1; radius < 90; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (System.Math.Max(System.Math.Abs(dx), System.Math.Abs(dy)) != radius)
                    {
                        continue;
                    }

                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (world.Map.Contains(at) && wanted(at))
                    {
                        return at;
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException("No tile in the valley poses this, so the guard proves nothing.");
    }
}

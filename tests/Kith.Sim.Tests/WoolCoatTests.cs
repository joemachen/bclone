using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W10 step 4 (`specs/warm-clothing.md §5.5`, §7): <b>the wool coat</b>. Three fleeces at the tailor's shop once the village has held
/// a coat's worth; it keeps the cold out (no chill outdoors, none under a fireless roof; a fire still thaws); it is cut for a grown
/// body, so a child of five to eleven fetches leather; a leather coat is worn through before the wool is fetched. The tailor sews
/// the warmest coat a store in reach has a batch for, for whoever is short of one.
/// </summary>
public sealed class WoolCoatTests
{
    private readonly ITestOutputHelper _output;

    public WoolCoatTests(ITestOutputHelper output) => _output = output;

    /// <summary>The fixture village with the shipped coat age (D767: from five), so a child of six is a coat's age and not a wool coat's.</summary>
    private static SimConfig Config => VillageFixtures.Village with { CoatFromAge = 5 };

    private static StoreBuilding TheWarehouse(SimWorld world) => world.AnyStoreOf(StoreKind.Warehouse);

    private static SimLoop InWinter(SimConfig config)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        while (loop.World.Clock.Season != Season.Winter)
        {
            loop.StepOnce();
        }

        return loop;
    }

    private static void Chill(SimWorld world, int ticks)
    {
        var hearth = new HearthSystem();
        for (int i = 0; i < ticks; i++)
        {
            foreach (Household household in world.Households)
            {
                household.Stockpile.Add(Goods.Firewood, 10);
            }

            hearth.Execute(world);
        }
    }

    private static GridPos FarFromAnyBuilding(SimWorld world)
    {
        for (int x = 0; x < world.Map.Width; x++)
        {
            for (int y = 0; y < world.Map.Height; y++)
            {
                var candidate = new GridPos(x, y);
                if (world.ShelterAt(candidate) == Shelter.Outdoors)
                {
                    return candidate;
                }
            }
        }

        throw new Xunit.Sdk.XunitException("The whole valley is under cover, which cannot be right.");
    }

    /// <summary>Everyone grown and bare, so the counts are the test's own.</summary>
    private static void EveryoneGrownAndBare(SimWorld world)
    {
        foreach (Villager villager in world.Villagers)
        {
            villager.AgeYears = Math.Max(villager.AgeYears, world.Config.AdultAge + 5);
            villager.LifeStage = LifeStage.Adult;
            villager.CoatDays = 0;
            villager.CoatGood = Goods.Clothing;
        }
    }

    /// <summary>The rows, as shipped: warmth, age, cloth, winters, names, the order, the limit and the hills' stock.</summary>
    [Fact]
    public void TheWoolCoatKeepsTheColdOutAndIsCutForAGrownBody()
    {
        SimConfig shipped = ShippedConfig.Load();
        var catalogue = new GoodsCatalog(shipped.GoodsCatalog);
        GoodRow wool = catalogue[Goods.WoolCoat];
        GoodRow leather = catalogue[Goods.Clothing];

        Assert.Equal("wool coats", wool.Name);
        Assert.Equal((GoodRow.KeepsTheColdOut, shipped.AdultAge, 3, "wool coat"), (wool.CoatWarmth, wool.WornFromAge, wool.CoatWinters, wool.CoatName));
        Assert.Equal(new[] { new MaterialCost(Goods.Wool, 3) }, wool.SewnFrom);
        Assert.Empty(wool.MadeFrom); // never a workshop's
        Assert.Equal((1, (int?)null, "leather coat"), (leather.CoatWarmth, leather.WornFromAge, leather.CoatName));
        Assert.Empty(leather.SewnFrom);
        Assert.Equal(new[] { Goods.WoolCoat, Goods.Clothing }, catalogue.CoatsBestFirst);
        Assert.Equal((3, 3), (shipped.WoolPerCoat, shipped.WoolCoatUnlockWool));

        SimWorld world = SimFactory.CreatePhase0(shipped, new InMemoryLogSink()).World;
        Assert.Equal(50, world.StockLimits.For(Goods.WoolCoat));
        Assert.Equal(shipped.CoatAge, world.WornFrom(Goods.Clothing));
        Assert.Equal(shipped.AdultAge, world.WornFrom(Goods.WoolCoat));
    }

    /// <summary>
    /// ⭐ Call 5: a wool coat — no chill outdoors, none under a fireless roof; a fire still thaws. The leather coat is unchanged: open
    /// ground at the roof's rate, and the roof's rate under one.
    /// </summary>
    [Fact]
    public void AWoolCoatKeepsTheColdOutAndAFireStillThaws()
    {
        SimWorld world = InWinter(Config).World;
        (Villager woolOut, Villager woolRoof, Villager leatherOut, Villager bareRoof) =
            (world.Villagers[0], world.Villagers[1], world.Villagers[2], world.Villagers[3]);
        Point open = Point.CentreOf(FarFromAnyBuilding(world));
        Point roof = TheWarehouse(world).Position;
        (woolOut.Position, woolRoof.Position, leatherOut.Position, bareRoof.Position) = (open, roof, open, roof);
        foreach (Villager v in new[] { woolOut, woolRoof, leatherOut, bareRoof })
        {
            v.Cold = 0;
            v.CoatDays = 0;
            v.CoatGood = Goods.Clothing;
        }

        (woolOut.CoatDays, woolOut.CoatGood) = (1_000, Goods.WoolCoat);
        (woolRoof.CoatDays, woolRoof.CoatGood) = (1_000, Goods.WoolCoat);
        leatherOut.CoatDays = 1_000;

        Chill(world, 20);
        _output.WriteLine($"wool out {woolOut.Cold}, wool under a roof {woolRoof.Cold}, leather out {leatherOut.Cold}, bare under a roof {bareRoof.Cold}");

        Assert.Equal((0, 0), (woolOut.Cold, woolRoof.Cold));
        Assert.True(leatherOut.Cold > 0);
        Assert.Equal(bareRoof.Cold, leatherOut.Cold);

        // A fire still thaws a cold body in a wool coat.
        Household home = world.HouseholdOf(woolOut);
        woolOut.Position = Point.CentreOf(world.HomePlaceOf(woolOut));
        Assert.Equal(Shelter.Fire, world.ShelterAt(woolOut.Tile));
        _ = home;
        woolOut.Cold = 500;
        Chill(world, 5);
        Assert.True(woolOut.Cold < 500, $"a fire did not thaw a wool-coated villager ({woolOut.Cold})");
    }

    /// <summary>
    /// ⭐ Call 6: a child of six fetches leather with wool coats on the shelf; the grown fetch wool, the warmest in reach.
    /// </summary>
    [Fact]
    public void AChildFetchesLeatherAndTheGrownFetchTheWarmest()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        EveryoneGrownAndBare(world);
        Villager six = world.Villagers[0];
        six.AgeYears = 6;
        six.LifeStage = LifeStage.Child;
        TheWarehouse(world).Store.Add(Goods.WoolCoat, 50);
        TheWarehouse(world).Store.Add(Goods.Clothing, 1);

        loop.Step(world.Config.TicksPerSeason);

        Assert.True(six.CoatDays > 0, "a child of six beside a shelf of coats took none");
        Assert.Equal(Goods.Clothing, six.CoatGood);
        Villager[] grown = world.Villagers.Where(v => v.Alive && v.AgeYears >= world.Config.AdultAge && v.CoatDays > 0).ToArray();
        Assert.NotEmpty(grown);
        Assert.All(grown, v => Assert.Equal(Goods.WoolCoat, v.CoatGood));
    }

    /// <summary>A child of six with only wool coats in the stores never walks for one — there is nothing there they can wear.</summary>
    [Fact]
    public void AChildNeverWalksForAWoolCoat()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        EveryoneGrownAndBare(world);
        Villager six = world.Villagers[0];
        six.AgeYears = 6;
        six.LifeStage = LifeStage.Child;
        StoreBuilding warehouse = TheWarehouse(world);
        warehouse.Store.Add(Goods.WoolCoat, 50);

        // The errand's store is set as the walk begins and cleared at the door — the walk itself is a travel state.
        bool walked = false;
        for (int t = 0; t < world.Config.TicksPerSeason; t++)
        {
            loop.StepOnce();
            walked |= six.ErrandX == warehouse.Tile.X && six.ErrandY == warehouse.Tile.Y;
        }

        Assert.False(walked, "a child of six walked to a store holding only coats cut for the grown");
        Assert.Equal(0, six.CoatDays);
    }

    /// <summary>
    /// ⭐ Worn out, then changed: a grown villager in leather keeps it with wool on the shelf, and when it wears through the kind goes
    /// with it (the leather again: sparse); then they fetch wool.
    /// </summary>
    [Fact]
    public void ALeatherCoatIsWornThroughBeforeTheWoolIsFetched()
    {
        SimLoop loop = InWinter(Config);
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        EveryoneGrownAndBare(world);
        foreach (Villager v in world.Villagers)
        {
            v.CoatDays = 500;
        }

        Villager wearer = world.Villagers[0];
        TheWarehouse(world).Store.Add(Goods.WoolCoat, 50);
        loop.Step(world.Config.TicksPerDay * 3);
        Assert.Equal(Goods.Clothing, wearer.CoatGood);
        Assert.True(wearer.CoatDays > 0);

        (wearer.CoatDays, wearer.CoatGood) = (1, Goods.WoolCoat);
        TheWarehouse(world).Store.TakeAll(Goods.WoolCoat);
        loop.Step(world.Config.TicksPerDay * 2);
        Assert.Equal((0, Goods.Clothing), (wearer.CoatDays, wearer.CoatGood));

        TheWarehouse(world).Store.Add(Goods.WoolCoat, 5);
        loop.Step(world.Config.TicksPerDay * 3);
        Assert.Equal(Goods.WoolCoat, wearer.CoatGood);
        Assert.True(wearer.CoatDays > 0);
    }

    /// <summary>
    /// ⭐ The tailor sews the warmest coat a store in reach has a batch for, for whoever is short — wool only once learned, leather
    /// while the children are short of it, leather when no wool is in reach.
    /// </summary>
    [Fact]
    public void TheTailorSewsWoolForTheGrownOnceLearned()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        TailorTests.RaiseAShop(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        EveryoneGrownAndBare(world);
        TheWarehouse(world).Store.Add(Goods.Leather, 100);
        TheWarehouse(world).Store.Add(Goods.Wool, 30);

        Assert.Equal(Goods.Clothing, world.BatchFor(JobKind.Tailor)!.Value.Output); // not learned: the leather, as it always was
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool - 1;
        Assert.Equal(Goods.Clothing, world.BatchFor(JobKind.Tailor)!.Value.Output);

        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        Batch wool = world.BatchFor(JobKind.Tailor)!.Value;
        Assert.Equal((Goods.Wool, 3, Goods.WoolCoat), (wool.Input, wool.InputPerBatch, wool.Output));

        // A child short of leather comes first.
        Villager six = world.Villagers[0];
        six.AgeYears = 6;
        six.LifeStage = LifeStage.Child;
        Assert.Equal(Goods.Clothing, world.BatchFor(JobKind.Tailor)!.Value.Output);
        TheWarehouse(world).Store.Add(Goods.Clothing, 1);
        Assert.Equal(Goods.WoolCoat, world.BatchFor(JobKind.Tailor)!.Value.Output);

        // No wool in reach: leather.
        TheWarehouse(world).Store.TakeAll(Goods.Wool);
        Assert.Equal(Goods.Clothing, world.BatchFor(JobKind.Tailor)!.Value.Output);

        // Wool in reach, and the grown in wool coats with a year's wear on the shelf: nobody wants one — leather.
        TheWarehouse(world).Store.Add(Goods.Wool, 30);
        Assert.Equal(Goods.WoolCoat, world.BatchFor(JobKind.Tailor)!.Value.Output);
        foreach (Villager v in world.Villagers.Where(v => v.AgeYears >= world.Config.AdultAge))
        {
            (v.CoatDays, v.CoatGood) = (500, Goods.WoolCoat);
        }

        TheWarehouse(world).Store.Add(Goods.WoolCoat, world.Villagers.Count);
        Assert.Equal(Goods.Clothing, world.BatchFor(JobKind.Tailor)!.Value.Output);
    }

    /// <summary>A staffed shop with fleeces in the warehouse sews wool coats, three fleeces each, and the grown wear them.</summary>
    /// <summary>⭐ The tailor's card says which coat and why (§5.5, call 7) — one copy of the choice, so the card cannot disagree.</summary>
    [Fact]
    public void TheTailorSaysWhichCoatAndWhy()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        Workplace shop = TailorTests.RaiseAShop(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        EveryoneGrownAndBare(world);
        TheWarehouse(world).Store.Add(Goods.Leather, 100);
        TheWarehouse(world).Store.Add(Goods.Wool, 30);
        string? Says() => world.SayWhichCoat(shop);

        Assert.Null(Says()); // not learned: nothing of wool shows (call 8)
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        Assert.Equal("sewing wool coats — the grown want them, and wool is in reach", Says());
        Assert.Equal(Goods.WoolCoat, world.BatchFor(JobKind.Tailor)!.Value.Output);

        Villager six = world.Villagers[0];
        (six.AgeYears, six.LifeStage) = (6, LifeStage.Child);
        Assert.StartsWith("sewing leather coats — the children are short of them", Says(), StringComparison.Ordinal);
        TheWarehouse(world).Store.Add(Goods.Clothing, 1);

        world.StockLimits.Set(Goods.WoolCoat, 0);
        Assert.Equal("sewing leather coats — you asked the village to keep 0 wool coats", Says());
        Assert.Equal(Goods.Clothing, world.BatchFor(JobKind.Tailor)!.Value.Output);
        world.StockLimits.Set(Goods.WoolCoat, 50);

        TheWarehouse(world).Store.TakeAll(Goods.Wool);
        Assert.Equal("sewing leather coats — no wool in reach", Says());

        TheWarehouse(world).Store.Add(Goods.Wool, 30);
        TheWarehouse(world).Store.Add(Goods.WoolCoat, world.Villagers.Count);
        Assert.Equal("sewing leather coats — every grown villager has a wool coat or one on the shelf", Says());

        Assert.Null(world.SayWhichCoat(HerdTests.RaiseABarn(world))); // a workplace that sews no coat
    }

    [Fact]
    public void AStaffedShopSewsWoolCoats()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        TailorTests.RaiseAShop(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        FoodChainTests.OnlyOneTradeWorks(world, JobKind.Tailor);
        EveryoneGrownAndBare(world);
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        TheWarehouse(world).Store.Add(Goods.Wool, 30);

        loop.Step(world.Config.TicksPerSeason);

        int spent = 30 - world.InStores(Goods.Wool);
        int woolCoats = world.InStores(Goods.WoolCoat) + world.Villagers.Count(v => v.Alive && v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat);
        _output.WriteLine($"{spent} wool spent, {woolCoats} wool coats on shelves and backs");
        Assert.True(woolCoats > 0, "a staffed shop with wool sewed no wool coat");
        Assert.Equal(woolCoats * world.Config.WoolPerCoat, spent);
    }

    /// <summary>
    /// ⭐ The fleeces in the barn's buffer reach a store: the shop is short of wool once learned, while the grown want wool coats and
    /// no store in reach holds a batch — never before, and not with three in the warehouse.
    /// </summary>
    [Fact]
    public void TheShopIsShortOfWoolOnlyOnceLearnedAndWanted()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        TailorTests.RaiseAShop(world);
        EveryoneGrownAndBare(world);

        Assert.False(world.AStandingShopIsShortOf(Goods.Wool, 3));
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        Assert.True(world.AStandingShopIsShortOf(Goods.Wool, 3));
        Assert.False(world.AStandingShopIsShortOf(Goods.Wool, 2)); // short of a batch in hand: nobody's walk

        TheWarehouse(world).Store.Add(Goods.Wool, 3);
        Assert.False(world.AStandingShopIsShortOf(Goods.Wool, 3));
        TheWarehouse(world).Store.TakeAll(Goods.Wool);

        // Everyone in a wool coat and a year's wear on the shelf: wanted by nobody.
        foreach (Villager v in world.Villagers)
        {
            (v.CoatDays, v.CoatGood) = (500, Goods.WoolCoat);
        }

        TheWarehouse(world).Store.Add(Goods.WoolCoat, world.Villagers.Count);
        Assert.False(world.AStandingShopIsShortOf(Goods.Wool, 3));
    }

    /// <summary>The coat's kind is a fact: hashed and saved only when it is not the leather; a save from before reads leather.</summary>
    [Fact]
    public void TheCoatsKindIsHashedAndSavedSparsely()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Villager wearer = world.Villagers[0];
        wearer.CoatDays = 90;
        ulong leather = StateHash.Compute(world);

        wearer.CoatGood = Goods.WoolCoat;
        ulong wool = StateHash.Compute(world);
        Assert.NotEqual(leather, wool);

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal(Goods.WoolCoat, loaded.World.Villagers[0].CoatGood);
        Assert.Equal(wool, StateHash.Compute(loaded.World));

        wearer.CoatGood = Goods.Clothing;
        Assert.Equal(leather, StateHash.Compute(world));
    }
}

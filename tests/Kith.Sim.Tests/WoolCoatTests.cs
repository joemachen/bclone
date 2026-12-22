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
/// the coat its card is set to — leather unless the player picks wool (D1057).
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
        // ⚠️ FOUR DAYS, NOT THREE (D1355): the claim is that they fetch the wool, not how soon — when the houses moved off other
        // buildings' ground (D1355) the coat went on 13 ticks after the wool was shelved, one past three days.
        loop.Step(world.Config.TicksPerDay * 4);
        Assert.Equal(Goods.WoolCoat, wearer.CoatGood);
        Assert.True(wearer.CoatDays > 0);
    }

    /// <summary>
    /// ⭐ THE SHOP SEWS THE COAT ITS CARD IS SET TO (Joe, D1057: *"no auto."*, *"Yes, leather default"*; `warm-clothing.md §12.2`):
    /// leather until the player picks wool — even with wool learned and in reach — and wool once picked, whoever is short; the wool
    /// coat refused before the village has learned it. It never switches by itself.
    /// </summary>
    [Fact]
    public void TheShopSewsTheCoatItIsSetTo()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        Workplace shop = TailorTests.RaiseAShop(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        EveryoneGrownAndBare(world);
        TheWarehouse(world).Store.Add(Goods.Leather, 100);
        TheWarehouse(world).Store.Add(Goods.Wool, 30);

        Assert.False(world.SetSewsCoat(shop, Goods.WoolCoat).Allowed); // not learned: refused
        Assert.Empty(world.CoatsSewnAt(shop));                          // and the card offers nothing (call 8)
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        Assert.Equal(new[] { Goods.Clothing, Goods.WoolCoat }, world.CoatsSewnAt(shop));

        // ⭐ Learned, wool in reach, the grown bare: still leather — nobody picked wool.
        Assert.Equal(Goods.Clothing, world.BatchAt(shop)!.Value.Output);
        Assert.Equal(Goods.Clothing, world.CoatSewnAt(shop));

        Assert.True(world.SetSewsCoat(shop, Goods.WoolCoat).Allowed);
        Batch wool = world.BatchAt(shop)!.Value;
        Assert.Equal((Goods.Wool, 3, Goods.WoolCoat), (wool.Input, wool.InputPerBatch, wool.Output));

        // A child short of leather does not flip it, and neither does no wool in reach: it waits, and says so.
        Villager six = world.Villagers[0];
        (six.AgeYears, six.LifeStage) = (6, LifeStage.Child);
        TheWarehouse(world).Store.TakeAll(Goods.Wool);
        Assert.Equal(Goods.WoolCoat, world.BatchAt(shop)!.Value.Output);
        string waits = world.WhyTheBatchWaits(shop)!;
        _output.WriteLine(waits);
        Assert.Contains("wool", waits, StringComparison.Ordinal);

        // Back to leather: the row's own, so nothing is kept.
        Assert.True(world.SetSewsCoat(shop, Goods.Clothing).Allowed);
        Assert.Null(shop.SewsCoat);
        Assert.Equal(Goods.Clothing, world.BatchAt(shop)!.Value.Output);

        Assert.False(world.SetSewsCoat(shop, Goods.Tools).Allowed);                         // not a coat
        Assert.False(world.SetSewsCoat(HerdTests.RaiseABarn(world), Goods.WoolCoat).Allowed); // a workplace that sews no coat
    }

    /// <summary>⭐ Two shops, two coats (§12.2): the pick is the shop's own, so one on wool and one on leather each sew their own.</summary>
    [Fact]
    public void TwoShopsSewTwoCoats()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        Workplace first = TailorTests.RaiseAShop(world);
        Workplace second = TailorTests.RaiseAShop(world);
        Assert.NotSame(first, second);
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;

        Assert.True(world.SetSewsCoat(second, Goods.WoolCoat).Allowed);
        Assert.Equal((Goods.Clothing, Goods.WoolCoat), (world.BatchAt(first)!.Value.Output, world.BatchAt(second)!.Value.Output));
    }

    /// <summary>
    /// ⭐ The tailor's card says which coat (D1057) — and, at a shop on wool, when the children are short of leather and no shop sews it.
    /// </summary>
    [Fact]
    public void TheTailorSaysWhichCoat()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        Workplace shop = TailorTests.RaiseAShop(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        EveryoneGrownAndBare(world);
        string? Says() => world.SayWhichCoat(shop);

        Assert.Null(Says()); // not learned: nothing of wool shows (call 8)
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        Assert.Equal("sewing leather coats", Says());
        world.SetSewsCoat(shop, Goods.WoolCoat);
        Assert.Equal("sewing wool coats", Says());

        Villager six = world.Villagers[0];
        (six.AgeYears, six.LifeStage) = (6, LifeStage.Child);
        Assert.Equal("sewing wool coats — the children are short of leather coats and no shop sews them; set one to leather coats", Says());

        TheWarehouse(world).Store.Add(Goods.Clothing, 1); // a leather coat on the shelf for the child
        Assert.Equal("sewing wool coats", Says());
        TheWarehouse(world).Store.TakeAll(Goods.Clothing);

        TailorTests.RaiseAShop(world); // a second shop, left on leather, sews for the children
        Assert.Equal("sewing wool coats", Says());

        Assert.Null(world.SayWhichCoat(HerdTests.RaiseABarn(world))); // a workplace that sews no coat
    }

    /// <summary>
    /// ⭐ A shop set to wool waits, and says why (§12.2): its limit met, or every grown villager with a wool coat or one on the shelf.
    /// </summary>
    [Fact]
    public void AShopOnWoolWaitsWhenNobodyWantsOne()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        Workplace shop = TailorTests.RaiseAShop(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        EveryoneGrownAndBare(world);
        TheWarehouse(world).Store.Add(Goods.Wool, 30);
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        world.SetSewsCoat(shop, Goods.WoolCoat);
        Assert.Null(world.WhyTheBatchWaits(shop));

        world.StockLimits.Set(Goods.WoolCoat, 0);
        Assert.StartsWith("Nothing to sew — you asked the village to keep 0 wool coats", world.WhyTheBatchWaits(shop), StringComparison.Ordinal);
        world.StockLimits.Set(Goods.WoolCoat, 50);

        foreach (Villager v in world.Villagers)
        {
            (v.CoatDays, v.CoatGood) = (500, Goods.WoolCoat);
        }

        TheWarehouse(world).Store.Add(Goods.WoolCoat, world.Villagers.Count);
        Assert.StartsWith("Nothing to sew — every grown villager has a wool coat or one on the shelf", world.WhyTheBatchWaits(shop), StringComparison.Ordinal);
    }

    /// <summary>A staffed shop set to wool, with fleeces in the warehouse, sews wool coats, three fleeces each, and the grown wear them.</summary>
    [Fact]
    public void AStaffedShopSetToWoolSewsWoolCoats()
    {
        (int spent, int woolCoats) = SewForASeason(setToWool: true);
        Assert.True(woolCoats > 0, "a staffed shop set to wool, with wool, sewed no wool coat");
        Assert.Equal(woolCoats * VillageFixtures.Village.WoolPerCoat, spent);
    }

    /// <summary>⭐ The same shop left on leather (the default, D1057) sews no wool coat, whatever wool lies in the warehouse.</summary>
    [Fact]
    public void AShopLeftOnLeatherSewsNoWool()
    {
        (int spent, int woolCoats) = SewForASeason(setToWool: false);
        Assert.Equal((0, 0), (spent, woolCoats));
    }

    private (int Spent, int WoolCoats) SewForASeason(bool setToWool)
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace shop = TailorTests.RaiseAShop(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        FoodChainTests.OnlyOneTradeWorks(world, JobKind.Tailor);
        EveryoneGrownAndBare(world);
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        TheWarehouse(world).Store.Add(Goods.Wool, 30);
        if (setToWool)
        {
            Assert.True(world.SetSewsCoat(shop, Goods.WoolCoat).Allowed);
        }

        loop.Step(world.Config.TicksPerSeason);

        int spent = 30 - world.InStores(Goods.Wool);
        int woolCoats = world.InStores(Goods.WoolCoat) + world.Villagers.Count(v => v.Alive && v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat);
        _output.WriteLine($"set to wool {setToWool}: {spent} wool spent, {woolCoats} wool coats on shelves and backs");
        return (spent, woolCoats);
    }

    /// <summary>
    /// ⭐ The fleeces in a barn's buffer reach a store only for a shop set to wool (D1057): short of wool once one is, never before,
    /// and not with three in the warehouse.
    /// </summary>
    [Fact]
    public void AShopIsShortOfWoolOnlyWhenSetToWool()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        Workplace shop = TailorTests.RaiseAShop(world);
        EveryoneGrownAndBare(world);
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;

        Assert.False(world.AStandingShopIsShortOf(Goods.Wool, 3)); // on leather
        world.SetSewsCoat(shop, Goods.WoolCoat);
        Assert.True(world.AStandingShopIsShortOf(Goods.Wool, 3));
        Assert.False(world.AStandingShopIsShortOf(Goods.Wool, 2)); // short of a batch in hand: nobody's walk

        TheWarehouse(world).Store.Add(Goods.Wool, 3);
        Assert.False(world.AStandingShopIsShortOf(Goods.Wool, 3));
    }

    /// <summary>⭐ The shop's pick is a fact (D1057): hashed and saved only when it is not the leather; a save from before reads leather.</summary>
    [Fact]
    public void TheShopsPickIsHashedAndSavedSparsely()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace shop = TailorTests.RaiseAShop(world);
        world.WoolEverHeld = world.Config.WoolCoatUnlockWool;
        ulong leather = StateHash.Compute(world);

        world.SetSewsCoat(shop, Goods.WoolCoat);
        ulong wool = StateHash.Compute(world);
        Assert.NotEqual(leather, wool);

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal(Goods.WoolCoat, loaded.World.Workplaces.Single(w => w.Id == shop.Id).SewsCoat);
        Assert.Equal(wool, StateHash.Compute(loaded.World));

        world.SetSewsCoat(shop, Goods.Clothing);
        Assert.Equal(leather, StateHash.Compute(world));
        JsonObject left = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(left))!.AsObject(), world.Config, null);
        Assert.Null(back.World.Workplaces.Single(w => w.Id == shop.Id).SewsCoat);
        Assert.Equal(leather, StateHash.Compute(back.World));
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

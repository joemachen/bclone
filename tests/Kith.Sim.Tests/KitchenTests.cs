using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7G, THE KITCHEN (`specs/kitchen.md`; every call decided under Joe's overnight word, his to overrule): what bread gave grain,
/// for every food group — a creamery makes the barn's milk into cheese, a smokehouse smokes meat and fish over firewood, and a
/// tavern keeper puts a pot on: a hot meal that is a share of every food group in it. ⛔ Never keeping: nothing rots (D37, D208).
/// </summary>
public sealed class KitchenTests
{
    private const int Cattle = 0;

    private readonly ITestOutputHelper _output;

    public KitchenTests(ITestOutputHelper output) => _output = output;

    private static StoreBuilding TheGranary(SimWorld world) =>
        world.StoreBuildings.First(s => s.Kind == StoreKind.Granary);

    private static SimWorld Reloaded(SimWorld world)
    {
        var loop = new SimLoop(world, Array.Empty<ISimSystem>());
        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(loop, "test", "2026-12-16 12:00", "test");
        return Kith.Sim.Persistence.SaveGame.Load(
            System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), world.Config).World;
    }

    private static void StepToTheStartOf(SimLoop loop, Season season)
    {
        do
        {
            loop.StepOnce();
        }
        while (!(loop.World.Clock.Season == season && loop.World.Clock.DayOfSeason == 1
            && loop.World.Tick % (ulong)loop.World.Config.TicksPerDay == 0UL));
    }

    // ---------------------------------------------------------------
    //  § The rows (§5.1)
    // ---------------------------------------------------------------

    /// <summary>The shipped rows at the spec's numbers: milk not food, three foods worth 2, two buildings, two trades, two techniques.</summary>
    [Fact]
    public void TheKitchensRowsLoadAtTheirNumbers()
    {
        SimConfig config = ShippedConfig.Load();
        config.Validate();
        GoodRow Row(Goods g) => config.GoodsCatalog[(int)g];

        Assert.Equal((GoodCategory.FuelAndGoods, true), (Row(Goods.Milk).Category, Row(Goods.Milk).KeptWithFood));
        Assert.Equal((2, FoodGroup.Meat), (Row(Goods.Cheese).Nutrition, Row(Goods.Cheese).FoodGroup));
        Assert.Equal((2, FoodGroup.Meat), (Row(Goods.SmokedMeat).Nutrition, Row(Goods.SmokedMeat).FoodGroup));
        Assert.Equal((2, FoodGroup.Fish), (Row(Goods.SmokedFish).Nutrition, Row(Goods.SmokedFish).FoodGroup));
        Assert.Equal(new[] { Goods.Meat, Goods.Pork, Goods.Venison, Goods.Boar, Goods.Rabbit }, Row(Goods.SmokedMeat).SmokedFrom);
        Assert.Equal(new[] { Goods.Fish }, Row(Goods.SmokedFish).SmokedFrom);

        // Cattle and goats give milk, a day a head; sheep, pigs and hens do not (the hens lay eggs).
        Assert.Equal(((Goods?)Goods.Milk, 1, "milking"), (config.Animals[Cattle].Lays, config.Animals[Cattle].DaysPerLay, config.Animals[Cattle].LaidWork));
        Assert.Equal((Goods?)Goods.Milk, config.Animals[4].Lays);
        Assert.Null(config.Animals[1].Lays);

        BatchRow dairy = config.BatchRows.Single(r => r.Trade == JobKind.DairyHand);
        BatchRow smoker = config.BatchRows.Single(r => r.Trade == JobKind.Smoker);
        Assert.Equal((Goods.Milk, 20, Goods.Cheese, 20, 0), (dairy.Input, dairy.InputPerBatch, dairy.Output, dairy.OutputPerBatch, dairy.Firing));
        Assert.Equal((Goods.Fish, 20, Goods.SmokedFish, 20, 3), (smoker.Input, smoker.InputPerBatch, smoker.Output, smoker.OutputPerBatch, smoker.Firing));

        Assert.Equal(new[] { ("a better mill", 7, 20), ("a better oven", 8, 20) },
            config.Techniques.Where(t => t.Id is 15 or 16).Select(t => (t.Name, t.Skill, t.YieldBonusPercent)).ToArray());
        Assert.Equal(20_000, config.SmokehouseUnlockFood);
    }

    // ---------------------------------------------------------------
    //  § The founding (§7)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ At the founding the kitchen is nowhere: neither building may be marked, none of its goods is known, and none of their starting
    /// limits is set — a limit is hashed (§7), so a village that never learns the kitchen mixes none.
    /// </summary>
    [Fact]
    public void AtTheFoundingTheKitchenIsNowhere()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        Assert.Contains("keep cattle or goats", world.WhyNotYet(BuildingKind.Creamery), StringComparison.Ordinal);
        Assert.Contains("of the 20,000 meat and fish", world.WhyNotYet(BuildingKind.Smokehouse), StringComparison.Ordinal);
        foreach (Goods good in new[] { Goods.Milk, Goods.Cheese, Goods.SmokedMeat, Goods.SmokedFish })
        {
            Assert.False(world.KnowsOf(good), $"{good} is known at the founding.");
            Assert.Null(world.StockLimits.For(good));
        }

        Assert.False(world.CreameryLearned || world.SmokehouseLearned || world.HotMealLearned);
    }

    // ---------------------------------------------------------------
    //  § The creamery (§5.1, §5.5)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The creamery is learned on a spring's first day when a barn keeps cattle with a herdsman seated; the milk is laid only while a
    /// creamery stands, and is never counted as food made (it is not food: the ledger, D397). Red with the creamery's check out of
    /// <c>CropSystem</c>, and with the laying gate gone.
    /// </summary>
    [Fact]
    public void ABarnOfCattleTeachesTheCreameryAndIsMilkedWhileOneStands()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 20);
        Assert.True(world.SetHerdKind(barn, Cattle).Allowed);
        barn.HerdHead = 6;
        Assert.False(world.CreameryLearned);

        StepToTheStartOf(loop, Season.Spring);
        loop.Step(1);
        _output.WriteLine($"the barn: {barn.HerdHead} head, {barn.WorkerIds.Count} seated");
        Assert.NotEmpty(barn.WorkerIds); // the allocator seated a herdsman
        Assert.True(world.CreameryLearned, "A barn of cattle with a herdsman came into the spring and taught nothing.");
        Assert.Null(world.WhyNotYet(BuildingKind.Creamery));
        Assert.Equal(500, world.StockLimits.For(Goods.Milk));
        Assert.Equal(1_000, world.StockLimits.For(Goods.Cheese));
        Assert.Null(world.StockLimits.For(Goods.SmokedFish)); // the smokehouse's, not yet learned

        AnimalRow cattle = world.Config.Animals[Cattle];
        barn.Store.TakeAll(Goods.Milk);
        int foodBefore = world.FoodEverProduced;
        world.LayTheDay(barn, cattle);
        Assert.Equal(0, barn.Store[Goods.Milk]); // no creamery stands: nobody milks for milk nobody can use
        Assert.Contains("no creamery stands", world.SayTheHerd(barn), StringComparison.Ordinal);

        FoodChainTests.RaiseA(world, BuildingKind.Creamery);
        world.LayTheDay(barn, cattle);
        Assert.Equal(barn.HerdHead, barn.Store[Goods.Milk]); // a head a day
        Assert.Equal(foodBefore, world.FoodEverProduced); // milk is not food
        Assert.True(world.KnowsOf(Goods.Milk));
        Assert.Contains("the herder is milking", world.SayTheHerd(barn), StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ A milk never takes the cull's room (the economy review's F6, D1292): the cows are milked while less than an armful of it waits
    /// in the barn. On Elderwood with a creamery, 1,246 milk filled the barn, the cull waited, and the beef went 2,700 → 0 → 0. Red with
    /// the armful's cap out of <c>LayTheDay</c> (a herd of 30, twenty days: 600 milk).
    /// </summary>
    [Fact]
    public void AMilkNeverTakesTheCullsRoom()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 40);
        Assert.True(world.SetHerdKind(barn, Cattle).Allowed);
        barn.HerdHead = 30;
        StepToTheStartOf(loop, Season.Spring);
        loop.Step(1);
        Assert.NotEmpty(barn.WorkerIds);
        FoodChainTests.RaiseA(world, BuildingKind.Creamery);

        AnimalRow cattle = world.Config.Animals[Cattle];
        barn.Store.TakeAll(Goods.Milk);
        for (int day = 0; day < 20; day++)
        {
            world.LayTheDay(barn, cattle);
        }

        _output.WriteLine($"milk in the barn after twenty days of a herd of {barn.HerdHead}: {barn.Store[Goods.Milk]}; room {barn.Store.FreeSpace}");
        Assert.Equal(world.Config.CarryCapacity, barn.Store[Goods.Milk]);
    }

    /// <summary>
    /// ⭐ The village hires a dairy hand from the shipped rows and makes cheese: 20 milk in, 20 cheese out, counted as food made (new
    /// food from what was not food, as bread is) — and the first cheese puts a pot on at the tavern. Red with the dairy hand out of
    /// <c>LabourAllocator.KindsInOrder</c>.
    /// </summary>
    [Fact]
    public void TheVillageHiresADairyHandAndMakesCheese()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.CreameryLearned = true;
        FoodChainTests.RaiseA(world, BuildingKind.Creamery);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        TheGranary(world).Store.Add(Goods.Milk, 200);

        int cheeseBefore = world.HeldAgainstItsLimit(Goods.Cheese);
        for (int tick = 0; tick < 2 * config.TicksPerSeason && world.FoodEverProducedOf(Goods.Cheese) == 0; tick++)
        {
            loop.StepOnce();
        }

        int made = world.FoodEverProducedOf(Goods.Cheese);
        _output.WriteLine($"cheese made {made}, held {world.HeldAgainstItsLimit(Goods.Cheese) - cheeseBefore}");
        Assert.True(made > 0, "The creamery made no cheese.");
        Assert.Equal(0, made % 20);
        Assert.True(world.HotMealLearned, "The first cheese put no pot on.");
    }

    // ---------------------------------------------------------------
    //  § The smokehouse (§5.3, §5.5)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The smokehouse is learned where the meat and fish brought in cross <c>smokehouse_unlock_food</c> — and not a unit before. Its
    /// limits are set then. Red with the check out of <c>RecordFoodProduced</c>.
    /// </summary>
    [Fact]
    public void MeatAndFishBroughtInTeachTheSmokehouse()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        world.RecordFoodProduced(Goods.Fish, 12_000);
        world.RecordFoodProduced(Goods.Produce, 50_000); // forage is not smoked: it counts for nothing here
        world.RecordFoodProduced(Goods.Venison, 7_999);
        Assert.False(world.SmokehouseLearned);
        Assert.Equal(19_999, world.SmokeableEver);
        world.RecordFoodProduced(Goods.Pork, 1);
        Assert.True(world.SmokehouseLearned);
        Assert.Null(world.WhyNotYet(BuildingKind.Smokehouse));
        Assert.Equal(1_000, world.StockLimits.For(Goods.SmokedFish));
        Assert.True(world.KnowsOf(Goods.SmokedMeat) && world.KnowsOf(Goods.SmokedFish));
        Assert.Null(world.StockLimits.For(Goods.Cheese)); // the creamery's, not yet learned
    }

    /// <summary>
    /// ⭐ The smokehouse's pick (the brewery's shape): fish by default; pork once pork is known; refused for what is not smoked and for
    /// a meat the village has never had. The batch follows the pick — pork in, smoked meat out — and its words say so.
    /// </summary>
    [Fact]
    public void ASmokehouseSmokesWhatItsCardIsSetTo()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        world.SmokehouseLearned = true;
        Workplace smokehouse = FoodChainTests.RaiseA(world, BuildingKind.Smokehouse);
        Assert.Equal(Goods.Fish, world.SmokedAt(smokehouse));
        Assert.Equal((Goods.Fish, Goods.SmokedFish, 3), (world.BatchAt(smokehouse)!.Value.Input, world.BatchAt(smokehouse)!.Value.Output, world.BatchAt(smokehouse)!.Value.Firing));

        Assert.False(world.SetSmokes(smokehouse, Goods.Wheat).Allowed);
        Assert.False(world.SetSmokes(smokehouse, Goods.Pork).Allowed); // never had
        world.RecordFoodProduced(Goods.Pork, 10);
        Assert.Contains(Goods.Pork, world.GoodsSmokedAt(smokehouse));
        Assert.True(world.SetSmokes(smokehouse, Goods.Pork).Allowed);
        Batch pork = world.BatchAt(smokehouse)!.Value;
        Assert.Equal((Goods.Pork, Goods.SmokedMeat), (pork.Input, pork.Output));
        Assert.Equal("smoking pork", world.WordsFor(JobKind.Smoker, smokehouse).Working);

        Assert.True(world.SetSmokes(smokehouse, Goods.Fish).Allowed);
        Assert.Null(smokehouse.Smokes); // back to the row's own: nothing saved, nothing hashed
    }

    /// <summary>
    /// ⭐ A smoking moves food from one good to another and never makes any (§5.2): the ledger (D397) counts the fish when it came in,
    /// so the smoked fish is not counted again — produced − eaten − held stays where it was across a smoking. Red with smoked food
    /// recorded as made.
    /// </summary>
    [Fact]
    public void ASmokingMakesNoFoodTheLedgerCannotSee()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.SmokehouseLearned = true;
        FoodChainTests.RaiseA(world, BuildingKind.Smokehouse);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        TheGranary(world).Store.Add(Goods.Fish, 200);
        TheGranary(world).Store.Add(Goods.Firewood, 60);

        int Drift() => world.FoodEverProduced + world.FoodEverBroughtIn - world.FoodEverEaten - world.FoodHeldAnywhere();
        int drift0 = Drift();
        int smoked = 0;
        for (int tick = 0; tick < 2 * config.TicksPerSeason && smoked == 0; tick++)
        {
            loop.StepOnce();
            Assert.Equal(drift0, Drift());
            smoked = world.Workplaces.Where(w => w.Kind == JobKind.Smoker).Sum(w => w.MadeEverOf(Goods.SmokedFish));
        }

        _output.WriteLine($"smoked fish made {smoked}");
        Assert.True(smoked > 0, "The smokehouse smoked nothing.");
        Assert.Equal(0, world.FoodEverProducedOf(Goods.SmokedFish));
        Assert.True(world.HotMealLearned);
    }

    /// <summary>
    /// ⭐ The fish in a granary and the firewood on a pile — where a village keeps them, since a granary keeps no firewood — and the
    /// smokehouse still lights: the firing comes from the nearest woodpile (§5.2, D1253). Measured on Joe's saves first: with "both in
    /// one store" a smokehouse beside 2,600 fish never smoked. Red with <c>StoreForTheBatch</c> asking one store for both.
    /// </summary>
    [Fact]
    public void ASmokehouseLightsItsFireFromTheWoodpile()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.SmokehouseLearned = true;
        FoodChainTests.RaiseA(world, BuildingKind.Smokehouse);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        StoreBuilding granary = TheGranary(world);
        Assert.False(world.GoodsCatalog.StoredBy(Goods.Firewood, granary.Kind));
        StoreBuilding woodpile = world.StoreBuildings.First(s => s.Kind != StoreKind.Market && world.GoodsCatalog.StoredBy(Goods.Firewood, s.Kind));
        granary.Store.TryTake(Goods.Firewood, granary.Store[Goods.Firewood]);
        granary.Store.Add(Goods.Fish, 200);
        woodpile.Store.Add(Goods.Firewood, 400);

        int smoked = 0;
        for (int tick = 0; tick < 2 * config.TicksPerSeason && smoked == 0; tick++)
        {
            loop.StepOnce();
            smoked = world.Workplaces.Where(w => w.Kind == JobKind.Smoker).Sum(w => w.MadeEverOf(Goods.SmokedFish));
        }

        _output.WriteLine($"smoked fish made {smoked}; the woodpile is a {woodpile.Kind}");
        Assert.True(smoked > 0, "The smokehouse never lit: its fish is in a granary and its firewood on a pile.");
    }

    // ---------------------------------------------------------------
    //  § The techniques (§0 call 9)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ <i>A better mill</i> known, a grind at the stones puts 24 flour on the shelf from 20 wheat — a technique, never a tool or
    /// mastery (D522 stands for those). Red with <c>YieldWithTechnique</c> out of <c>FinishABatch</c>.
    /// </summary>
    [Fact]
    public void ABetterMillGrindsAFifthMore()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        int mill = world.TechniquesCatalog.FromSkill(7);
        Assert.Equal("a better mill", world.TechniquesCatalog[mill].Name);
        Assert.Equal(20, world.YieldWithTechnique(JobKind.Miller, 20));
        world.KnowledgeStates[mill] = KnowledgeState.Known;
        Assert.Equal(24, world.YieldWithTechnique(JobKind.Miller, 20));
        Assert.Equal(20, world.YieldWithTechnique(JobKind.Baker, 20)); // the oven's is its own

        FoodChainTests.RaiseA(world, BuildingKind.Mill);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        FoodChainTests.OnlyOneTradeWorks(world, JobKind.Miller);
        TheGranary(world).Store.Add(Goods.Wheat, 400);
        int wheatBefore = world.StoreBuildings.Sum(s => s.Store[Goods.Wheat]);
        // Known posed each tick, as `BlightTests` does: with nobody alive who knows it the knowledge pass would forget it again.
        for (int tick = 0; tick < config.TicksPerSeason && world.FlourEverGround < 48; tick++)
        {
            world.KnowledgeStates[mill] = KnowledgeState.Known;
            loop.StepOnce();
        }

        int grinds = (wheatBefore - world.StoreBuildings.Sum(s => s.Store[Goods.Wheat])) / config.WheatPerGrind;
        _output.WriteLine($"{world.FlourEverGround} flour in {grinds} grinds");
        Assert.True(grinds > 0, "A staffed mill ground nothing.");
        Assert.Equal(grinds * 24, world.FlourEverGround);
    }

    // ---------------------------------------------------------------
    //  § The pot (§5.4)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A hot meal is a share of every food group in the pot, the least-had group first where it does not come out even; worth two a
    /// unit at least; eaten, so the ledger counts it. Red with the meal rule's plain plate in its place.
    /// </summary>
    [Fact]
    public void AHotMealIsAShareOfEveryGroupInThePot()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        world.BarleyLearned = true;
        world.HotMealLearned = true;
        Workplace tavern = FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        tavern.Store.Add(Goods.Produce, 12);
        tavern.Store.Add(Goods.Fish, 12);
        tavern.Store.Add(Goods.Meat, 12);
        Villager eater = world.Villagers.First(v => v.CanWork);
        int eaten = world.FoodEverEaten;

        Assert.True(world.TakeAHotMeal(tavern, eater, 6, out int worth, out _));
        Assert.Equal((10, 10, 10), (tavern.Store[Goods.Produce], tavern.Store[Goods.Fish], tavern.Store[Goods.Meat]));
        Assert.Equal(12, worth); // six units, worth two each — more than the plain six
        Assert.Equal(eaten + 6, world.FoodEverEaten);
    }

    /// <summary>
    /// ⭐ The keeper fetches for the pot from the shipped rows once a pot is put on, and a hungry visitor eats there: the tavern's store
    /// holds food, and a visitor's hunger falls at the tavern. Red with the pot's fetch out of <c>KeepTheTavern</c>.
    /// </summary>
    [Fact]
    public void TheKeeperFillsThePotAndAHungryVisitorEats()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.BarleyLearned = true;
        world.HotMealLearned = true;
        Workplace tavern = FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        TheGranary(world).Store.Add(Goods.Ale, 40);
        TheGranary(world).Store.Add(Goods.Fish, 300);

        // Only the keeper puts food in the pot and only a supper takes it out (nobody clears a tavern), so a fall is somebody eating.
        int most = 0, eaten = 0, was = 0;
        for (int tick = 0; tick < 4 * config.TicksPerSeason && (most == 0 || eaten == 0); tick++)
        {
            loop.StepOnce();
            int now = world.FoodIn(tavern.Store);
            eaten += Math.Max(0, was - now);
            was = now;
            most = Math.Max(most, now);
        }

        _output.WriteLine($"the pot held {most} at most, {eaten} eaten out of it; {world.SayThePot(tavern)}");
        Assert.True(most > 0, "The keeper never carried food to the pot.");
        Assert.True(eaten > 0, "Nobody came in hungry enough to eat from the pot.");
        Assert.Contains(world.FoodIn(tavern.Store) > 0 ? "A pot on" : "The pot is empty", world.SayThePot(tavern) ?? string.Empty, StringComparison.Ordinal);
        tavern.Store.Add(Goods.Fish, 80); // a full pot's worth of one food — an armful many times over
        Assert.Null(world.GoodWorthClearing(tavern)); // nobody carries the pot off to a store
    }

    /// <summary>
    /// ⭐ A keeper on the pot's road walks it, though the cups want drink and a store holds it (D1253): measured on Joe's Elderwood, a
    /// busy tavern's keeper set out for the pot and was turned back for ale the next tick, every time — the pot empty two years. Red
    /// with the pot's leg asked again from scratch each tick (the walk's own case out of <c>BehaviorSystem</c>).
    /// </summary>
    [Fact]
    public void AKeeperOnThePotsRoadIsNotTurnedBackForTheCups()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.BarleyLearned = true;
        world.HotMealLearned = true;
        Workplace tavern = FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        StoreBuilding granary = TheGranary(world);
        granary.Store.Add(Goods.Ale, 400);
        granary.Store.Add(Goods.Fish, 300);
        for (int tick = 0; tick < 2 * config.TicksPerSeason && tavern.WorkerIds.Count == 0; tick++)
        {
            loop.StepOnce();
        }

        Villager keeper = world.Villagers.First(v => tavern.WorkerIds.Contains(v.Id));
        tavern.Store.TryTake(Goods.Ale, tavern.Store[Goods.Ale]);
        foreach (Goods food in Enum.GetValues<Goods>().Where(g => tavern.Store[g] > 0 && world.GoodsCatalog.Edible(g)))
        {
            tavern.Store.TryTake(food, tavern.Store[food]);
        }

        foreach (Goods held in Enum.GetValues<Goods>())
        {
            keeper.Carried.TakeAll(held);
        }

        keeper.ActionTicksRemaining = 0;
        keeper.ErrandX = granary.Tile.X;
        keeper.ErrandY = granary.Tile.Y;
        keeper.State = VillagerState.FetchingForThePot;
        Assert.True(world.TavernWantsDrink(tavern) && world.PotWantsFood(tavern));

        bool potted = false;
        string seen = string.Empty;
        for (int tick = 0; tick < config.TicksPerSeason && !potted; tick++)
        {
            loop.StepOnce();
            seen += keeper.State + " ";
            potted = keeper.State == VillagerState.CarryingToThePot || world.FoodIn(tavern.Store) > 0;
        }

        _output.WriteLine(seen.Length > 400 ? seen[..400] : seen);
        Assert.True(potted, "The keeper turned back from the pot's road for the cups.");
    }

    // ---------------------------------------------------------------
    //  § The telling (§5.5, D1395)
    // ---------------------------------------------------------------

    private const string ThePotsAlert = "A pot on at the tavern";

    private static (SimWorld World, InMemoryLogSink Log) AVillage()
    {
        var log = new InMemoryLogSink();
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), log).World;
        world.CreameryLearned = world.SmokehouseLearned = world.BarleyLearned = true;
        return (world, log);
    }

    /// <summary>A batch come out of its own building, as the trades hand it in.</summary>
    private static void Made(SimWorld world, Goods good)
    {
        BuildingKind kind = good == Goods.Cheese ? BuildingKind.Creamery : BuildingKind.Smokehouse;
        JobKind trade = good == Goods.Cheese ? JobKind.DairyHand : JobKind.Smoker;
        Workplace at = world.Workplaces.FirstOrDefault(w => w.Kind == trade && !w.IsSite) ?? FoodChainTests.RaiseA(world, kind);
        world.Batched(at, good, 20);
    }

    private static Moment[] Alerts(SimWorld world) => world.Moments.Where(m => m.Title == ThePotsAlert).ToArray();

    private static string[] SaidOfAHotMeal(InMemoryLogSink log) =>
        log.Entries.Where(e => e.Message.Contains("hot meal", StringComparison.Ordinal)).Select(e => e.Message).ToArray();

    /// <summary>
    /// ⭐ Joe: <i>"'a pot on the tavern' shows up even though i dont have a tavern built"</i>. The first cheese or smoked food in a village
    /// with no tavern raises no alert: one line in the log says a tavern could serve hot meals. The pot is learned all the same, and
    /// nothing more is said at the second batch, or the first of the other kind.
    /// </summary>
    [Theory]
    [InlineData(Goods.Cheese, Goods.SmokedFish, "cheese")]
    [InlineData(Goods.SmokedFish, Goods.Cheese, "smoked fish")]
    [InlineData(Goods.SmokedMeat, Goods.SmokedMeat, "smoked meat")]
    public void WithNoTavernTheFirstCheeseOrSmokedFoodIsOnlyALineInTheLog(Goods first, Goods next, string named)
    {
        (SimWorld world, InMemoryLogSink log) = AVillage();
        Made(world, first);
        Assert.True(world.HotMealLearned);
        Assert.Empty(Alerts(world));
        string said = Assert.Single(SaidOfAHotMeal(log));
        _output.WriteLine(said);
        Assert.Contains($"With {named} on the shelves", said, StringComparison.Ordinal);
        Assert.Contains("a tavern could serve", said, StringComparison.Ordinal);

        Made(world, first);
        Made(world, next);
        Assert.Empty(Alerts(world));
        Assert.Single(SaidOfAHotMeal(log));
    }

    /// <summary>A village that cannot build a tavern yet is not told of one (D1381): the line names none, and the alert still comes with the tavern.</summary>
    [Fact]
    public void AVillageThatCannotBuildATavernIsNotToldOfOne()
    {
        (SimWorld world, InMemoryLogSink log) = AVillage();
        world.BarleyLearned = false;
        Made(world, Goods.Cheese);
        string said = Assert.Single(SaidOfAHotMeal(log));
        _output.WriteLine(said);
        Assert.DoesNotContain("tavern", said, StringComparison.Ordinal);
        Assert.Empty(Alerts(world));

        world.BarleyLearned = true;
        FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        Assert.Single(Alerts(world));
    }

    /// <summary>
    /// The tavern built second raises the alert when it is finished and not while it is a site, once: a second tavern and more cheese say
    /// nothing. Its words do not claim the cheese of years ago is on the shelves.
    /// </summary>
    [Fact]
    public void TheTavernBuiltSecondRaisesTheAlertWhenItIsFinished()
    {
        (SimWorld world, InMemoryLogSink log) = AVillage();
        FoodChainTests.RaiseA(world, BuildingKind.Creamery);
        GridPos home = world.Map.FoundingSite;
        GridPos at = Enumerable.Range(-20, 41).SelectMany(dy => Enumerable.Range(-20, 41).Select(dx => new GridPos(home.X + dx, home.Y + dy)))
            .First(t => world.CanBuildAt(BuildingKind.Tavern, t).Allowed);
        Assert.True(world.Mark(BuildingKind.Tavern, at).Allowed);
        Workplace site = world.Workplaces.Single(w => w.Construction?.Kind == BuildingKind.Tavern);
        Made(world, Goods.Cheese);
        Assert.Empty(Alerts(world)); // a site is no tavern
        FoodChainTests.RaiseA(world, BuildingKind.Smokehouse);
        Assert.Empty(Alerts(world)); // nor is a smokehouse

        BuildFixtures.StockTheSite(site);
        while (!site.Construction!.IsFinished)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        Moment alert = Assert.Single(Alerts(world));
        _output.WriteLine(alert.Body);
        Assert.False(alert.WaitsToBeDismissed);
        Assert.DoesNotContain("on the shelves", alert.Body, StringComparison.Ordinal);
        Assert.Contains("The tavern stands, and the village has", alert.Body, StringComparison.Ordinal);

        FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        Made(world, Goods.Cheese);
        Made(world, Goods.SmokedFish);
        Assert.Single(Alerts(world));
        Assert.Equal(2, SaidOfAHotMeal(log).Length); // the line, then the alert's own
    }

    /// <summary>With a tavern standing, shut or not, the first cheese or smoked food raises the alert as it always did, and no line beside it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithATavernStandingTheFirstBatchRaisesTheAlert(bool shut)
    {
        (SimWorld world, InMemoryLogSink log) = AVillage();
        Workplace tavern = FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        tavern.Closed = shut;
        Assert.Empty(Alerts(world));
        Assert.Empty(SaidOfAHotMeal(log));

        Made(world, Goods.SmokedFish);
        Assert.StartsWith("With smoked fish on the shelves", Assert.Single(Alerts(world)).Body, StringComparison.Ordinal);
        Assert.Single(SaidOfAHotMeal(log));

        FoodChainTests.RaiseA(world, BuildingKind.Tavern);
        Assert.Single(Alerts(world));
    }

    /// <summary>
    /// A save made between the two still raises the alert when the tavern is finished; one from before this, told already, never again —
    /// his Millbrook, whose tavern came after its alert.
    /// </summary>
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void ASaveBetweenTheTwoRaisesItLaterAndAnOldOneIsNotToldAgain(bool toldBefore, int alerts)
    {
        (SimWorld world, _) = AVillage();
        if (toldBefore)
        {
            world.HotMealLearned = true;
        }
        else
        {
            Made(world, Goods.Cheese);
        }

        Assert.Empty(Alerts(world));
        SimWorld loaded = Reloaded(world);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded));
        FoodChainTests.RaiseA(loaded, BuildingKind.Tavern);
        Assert.Equal(alerts, Alerts(loaded).Length);

        SimWorld again = Reloaded(loaded);
        FoodChainTests.RaiseA(again, BuildingKind.Tavern);
        Assert.Equal(alerts, Alerts(again).Length);
    }

    // ---------------------------------------------------------------
    //  § State (§7)
    // ---------------------------------------------------------------

    /// <summary>⭐ The three latches and a smokehouse's pick are saved and hashed — each only when set, so a village without them is unmoved.</summary>
    [Fact]
    public void TheKitchensStateIsSavedAndHashedOnlyWhenSet()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        ulong before = StateHash.Compute(world);
        world.CreameryLearned = true;
        ulong creamery = StateHash.Compute(world);
        world.SmokehouseLearned = true;
        ulong smokehouse = StateHash.Compute(world);
        world.HotMealLearned = true;
        ulong pot = StateHash.Compute(world);
        Assert.Equal(4, new[] { before, creamery, smokehouse, pot }.Distinct().Count());

        Workplace house = FoodChainTests.RaiseA(world, BuildingKind.Smokehouse);
        world.RecordFoodProduced(Goods.Pork, 10);
        ulong onFish = StateHash.Compute(world);
        Assert.True(world.SetSmokes(house, Goods.Pork).Allowed);
        Assert.NotEqual(onFish, StateHash.Compute(world));

        SimWorld loaded = Reloaded(world);
        Assert.True(loaded.CreameryLearned && loaded.SmokehouseLearned && loaded.HotMealLearned);
        Assert.Equal(Goods.Pork, loaded.FindWorkplace(house.Id)!.Smokes);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded));
    }
}

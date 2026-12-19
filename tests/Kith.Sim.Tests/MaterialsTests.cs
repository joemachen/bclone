using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7H, BUILDING MATERIALS (`specs/materials.md`; every call decided under Joe's overnight word, his to overrule): what the village
/// can build follows what it has learned to make. Planks from a sawpit, cut stone and slate from a mason's yard, clay dug on the bank
/// and fired into bricks and roof tiles in a kiln; the church and the manor priced in them; and a roof that answers fire — a building
/// re-roofed in slate or tile never burns.
/// </summary>
public sealed class MaterialsTests
{
    private readonly ITestOutputHelper _output;

    public MaterialsTests(ITestOutputHelper output) => _output = output;

    private static SimWorld Reloaded(SimWorld world)
    {
        var loop = new SimLoop(world, Array.Empty<ISimSystem>());
        System.Text.Json.Nodes.JsonObject document = Kith.Sim.Persistence.SaveGame.Capture(loop, "test", "2026-12-16 12:00", "test");
        return Kith.Sim.Persistence.SaveGame.Load(
            System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), world.Config).World;
    }

    private static int Of(BuildingRecipe recipe, Goods goods) => recipe.Of(goods);

    // ---------------------------------------------------------------
    //  § The rows (§5.1)
    // ---------------------------------------------------------------

    /// <summary>The shipped rows at the spec's numbers: six goods, four buildings, four trades, the two re-priced, the four knobs.</summary>
    [Fact]
    public void TheMaterialsRowsLoadAtTheirNumbers()
    {
        SimConfig config = ShippedConfig.Load();
        config.Validate();
        GoodRow Row(Goods g) => config.GoodsCatalog[(int)g];

        Assert.Equal((Goods?)Goods.Logs, Row(Goods.Planks).UntilMade);
        Assert.Equal((Goods?)Goods.Stone, Row(Goods.CutStone).UntilMade);
        Assert.Equal((Goods?)Goods.Stone, Row(Goods.Bricks).UntilMade);
        Assert.Equal((Goods?)Goods.Stone, Row(Goods.Slate).UntilMade);
        Assert.Null(Row(Goods.Clay).UntilMade);
        Assert.Null(Row(Goods.RoofTiles).UntilMade);
        Assert.Equal(new[] { Goods.RoofTiles, Goods.Slate },
            Enumerable.Range(0, config.GoodsCatalog.Count).Where(i => config.GoodsCatalog[i].Roof).Select(i => (Goods)i).ToArray());

        BuildingRecipe church = BuildingRecipe.For(BuildingKind.Church, config);
        Assert.Equal((20, 40, 20, 0, 0), (Of(church, Goods.Planks), Of(church, Goods.CutStone), Of(church, Goods.Slate), Of(church, Goods.Logs), Of(church, Goods.Stone)));
        BuildingRecipe manor = BuildingRecipe.For(BuildingKind.Manor, config);
        Assert.Equal((15, 30, 0), (Of(manor, Goods.CutStone), Of(manor, Goods.Bricks), Of(manor, Goods.Stone)));
        Assert.Equal(20, Of(BuildingRecipe.For(BuildingKind.Kiln, config), Goods.CutStone));

        BatchRow mason = config.BatchRows.Single(r => r.Trade == JobKind.Mason);
        BatchRow potter = config.BatchRows.Single(r => r.Trade == JobKind.Potter);
        BatchRow digger = config.BatchRows.Single(r => r.Trade == JobKind.ClayDigger);
        Assert.Equal((Goods.Stone, Goods.CutStone, (Goods?)Goods.Slate, 0), (mason.Input, mason.Output, mason.OrOutput, mason.Firing));
        Assert.Equal((Goods.Clay, Goods.Bricks, (Goods?)Goods.RoofTiles, 3), (potter.Input, potter.Output, potter.OrOutput, potter.Firing));
        Assert.True(digger.Dug);
        Assert.Equal((Goods.Clay, Goods.Clay), (digger.Input, digger.Output));

        Assert.Equal(("a better kiln", 29, 20), config.Techniques.Where(t => t.Id == 17).Select(t => (t.Name, t.Skill, t.YieldBonusPercent)).Single());
        Assert.Equal((3_000, 1_000, 2_000, 3, 12), (config.SawpitUnlockLogs, config.MasonsYardUnlockStone, config.KilnUnlockBread, config.ReroofPerTile, config.ReroofWorkTicks));
    }

    // ---------------------------------------------------------------
    //  § The founding and the three latches (§5.2)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ At the founding none of the four may be marked, none of the six goods is known, and none of their starting limits is set — a
    /// limit is hashed, so a village that never learns the materials mixes none.
    /// </summary>
    [Fact]
    public void AtTheFoundingTheMaterialsAreNowhere()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        Assert.Contains("of the 3,000 logs", world.WhyNotYet(BuildingKind.Sawpit), StringComparison.Ordinal);
        Assert.Contains("of the 1,000 stone", world.WhyNotYet(BuildingKind.MasonsYard), StringComparison.Ordinal);
        Assert.Contains("of the 2,000 bread", world.WhyNotYet(BuildingKind.Kiln), StringComparison.Ordinal);
        Assert.Contains("of the 2,000 bread", world.WhyNotYet(BuildingKind.ClayPit), StringComparison.Ordinal);
        foreach (Goods good in new[] { Goods.Planks, Goods.CutStone, Goods.Clay, Goods.Bricks, Goods.RoofTiles, Goods.Slate })
        {
            Assert.False(world.KnowsOf(good), $"{good} is known at the founding.");
            Assert.Null(world.StockLimits.For(good));
        }

        Assert.False(world.SawpitLearned || world.MasonsYardLearned || world.KilnLearned);
    }

    /// <summary>
    /// ⭐ The sawpit is learned where the logs felled cross <c>sawpit_unlock_logs</c>, and not a log before; the planks' limit is set
    /// then, with a moment. Red with the check out of <c>Felled</c>.
    /// </summary>
    [Fact]
    public void FellingTeachesTheSawpit()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        world.Felled(world.Config.SawpitUnlockLogs - 1 - world.LogsEverFelled);
        Assert.False(world.SawpitLearned);
        world.Felled(1);
        Assert.True(world.SawpitLearned);
        Assert.Null(world.WhyNotYet(BuildingKind.Sawpit));
        Assert.True(world.KnowsOf(Goods.Planks));
        Assert.Equal(20, world.StockLimits.For(Goods.Planks)); // a church's 20 since D1292 (D1267's rule; 300 until then)
        Assert.Null(world.StockLimits.For(Goods.CutStone)); // the mason's, not yet learned
        Assert.Contains(world.Moments, m => m.Title == "A log sawn into boards");
    }

    /// <summary>
    /// ⭐ A quarry standing into a spring no longer teaches the mason's yard (D1266, Joe: <i>"All five, as recommended"</i> — D: the yard at
    /// 1,000 stone laid in buildings). Ravenscar learned it at Year 34 with 30 stone laid in a year, and its masons dressed 200 of the 225
    /// quarried while its cottage waited for stone. A spring still learns it for a count already past the knob — an older save, back-filled
    /// at load — and both its goods' limits are set, at their new, low numbers (E). Red with the quarry's check left in.
    /// </summary>
    [Fact]
    public void AQuarryAloneNoLongerTeachesTheMasonsYard()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink());
        SimWorld world = loop.World;
        QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Assert.False(world.MasonsYardLearned); // a quarry into a spring, and too little stone laid

        world.StoneEverLaid = world.Config.MasonsYardUnlockStone; // an older save's count, back-filled past the knob
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        Assert.False(world.MasonsYardLearned); // not until the spring
        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Assert.True(world.MasonsYardLearned);
        Assert.Null(world.WhyNotYet(BuildingKind.MasonsYard));
        Assert.Equal((40, 20), (world.StockLimits.For(Goods.CutStone), world.StockLimits.For(Goods.Slate)));
        Assert.True(world.KnowsOf(Goods.CutStone) && world.KnowsOf(Goods.Slate));
    }

    /// <summary>
    /// ⭐ The kiln and the clay pit are learned where the bread baked crosses <c>kiln_unlock_bread</c>. The clay pit may be marked at
    /// once; the kiln still waits on cut stone (call 6), and says so with the mason's yard's own reason. Red with the check out of
    /// <c>Batched</c>, and with the materials' gate out of <c>WhyNotYet</c>.
    /// </summary>
    [Fact]
    public void BreadTeachesTheKilnWhichWaitsOnCutStone()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        Workplace mill = FoodChainTests.RaiseA(world, BuildingKind.Mill);
        world.Batched(mill, Goods.Bread, world.Config.KilnUnlockBread - 20);
        Assert.False(world.KilnLearned);
        world.Batched(mill, Goods.Bread, 20);
        Assert.True(world.KilnLearned);
        Assert.Null(world.WhyNotYet(BuildingKind.ClayPit));
        Assert.Equal((300, 200, 20), (world.StockLimits.For(Goods.Clay), world.StockLimits.For(Goods.Bricks), world.StockLimits.For(Goods.RoofTiles))); // tiles 20 since D1292 (200 until then)

        string? kiln = world.WhyNotYet(BuildingKind.Kiln);
        _output.WriteLine(kiln);
        Assert.Contains("built of cut stone, and nobody here makes it yet", kiln, StringComparison.Ordinal);
        Assert.Contains("of the 1,000 stone", kiln, StringComparison.Ordinal); // the mason's yard's reason (D1266)
        Assert.False(world.Mark(BuildingKind.Kiln, world.Map.FoundingSite).Allowed);

        world.MasonsYardLearned = true;
        Assert.Null(world.WhyNotYet(BuildingKind.Kiln));
    }

    // ---------------------------------------------------------------
    //  § The two-good workshops (§5.3, call 3)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A mason's yard dresses whichever of its two goods the village holds fewer of — cut stone on a tie, the row's own — and the other
    /// when one is at its limit; it says which and why. Red with <c>OtherOutputBatch</c> out of <c>ChosenBatchAt</c>.
    /// </summary>
    [Fact]
    public void AMasonsYardMakesWhicheverTheVillageHasFewerOf()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        world.MasonsYardLearned = true;
        Workplace yard = FoodChainTests.RaiseA(world, BuildingKind.MasonsYard);
        Assert.Equal(Goods.CutStone, world.BatchAt(yard)!.Value.Output); // a tie: the row's own
        Assert.Contains("as much of it as of slate", world.WhichOfItsTwo(yard), StringComparison.Ordinal);

        yard.Store.Add(Goods.CutStone, 40);
        Batch slate = world.BatchAt(yard)!.Value;
        Assert.Equal((Goods.Stone, Goods.Slate), (slate.Input, slate.Output));
        Assert.Equal("a dressing of slate", slate.OneOf);
        Assert.Contains("Making slate — the village holds fewer of it than of cut stone", world.WhichOfItsTwo(yard), StringComparison.Ordinal);

        yard.Store.Add(Goods.Slate, 60);
        Assert.Equal(Goods.CutStone, world.BatchAt(yard)!.Value.Output);

        world.StockLimits.Set(Goods.CutStone, 40); // met: the other, though the village holds more of it
        Assert.Equal(Goods.Slate, world.BatchAt(yard)!.Value.Output);
        Assert.Contains("all the cut stone you asked it to keep", world.WhichOfItsTwo(yard), StringComparison.Ordinal);

        world.StockLimits.Set(Goods.Slate, 0); // both met: the row's own, and the limit stops it as ever
        Assert.Equal(Goods.CutStone, world.BatchAt(yard)!.Value.Output);
        Assert.NotNull(world.WhyTheBatchWaits(yard));
    }

    /// <summary>The kiln fires clay over a fire (firing 3), into bricks or roof tiles by the same rule; a better kiln gives 24 from 20.</summary>
    [Fact]
    public void AKilnFiresBricksOrTilesAndABetterKilnAFifthMore()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        (world.MasonsYardLearned, world.KilnLearned) = (true, true);
        Workplace kiln = FoodChainTests.RaiseA(world, BuildingKind.Kiln);
        Batch bricks = world.BatchAt(kiln)!.Value;
        Assert.Equal((Goods.Clay, Goods.Bricks, 3), (bricks.Input, bricks.Output, bricks.Firing));
        kiln.Store.Add(Goods.Bricks, 20);
        Assert.Equal(Goods.RoofTiles, world.BatchAt(kiln)!.Value.Output);
        Assert.Equal("a firing of roof tiles", world.BatchAt(kiln)!.Value.OneOf);

        int better = world.TechniquesCatalog.FromSkill(29);
        Assert.Equal("a better kiln", world.TechniquesCatalog[better].Name);
        Assert.Equal(20, world.YieldWithTechnique(JobKind.Potter, 20));
        world.KnowledgeStates[better] = KnowledgeState.Known;
        Assert.Equal(24, world.YieldWithTechnique(JobKind.Potter, 20));
        Assert.Equal(20, world.YieldWithTechnique(JobKind.Mason, 20));
    }

    /// <summary>
    /// ⭐ The kiln fetches its firing from the nearest woodpile wherever its clay lies (`firing_from_the_woodpile`, found by the measure,
    /// D1255): its clay sits in a warehouse that could keep firewood but holds none, the firewood on another store — and it fires. Red
    /// with the row's flag unread: "both in one store", and on copies of Joe's saves three kilns of five never fired beside 300 clay.
    /// </summary>
    [Fact]
    public void AKilnFetchesItsFiringFromTheWoodpile()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        (world.MasonsYardLearned, world.KilnLearned) = (true, true);
        Workplace kiln = FoodChainTests.RaiseA(world, BuildingKind.Kiln);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        StoreBuilding woodpile = world.StoreBuildings.First(s => s.Kind != StoreKind.Market && world.GoodsCatalog.StoredBy(Goods.Firewood, s.Kind));
        StoreBuilding clayStore = WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Warehouse, kiln.Tile);
        Assert.NotSame(woodpile, clayStore);
        Assert.True(world.GoodsCatalog.StoredBy(Goods.Firewood, clayStore.Kind)); // it could keep firewood — it holds none
        clayStore.Store.TryTake(Goods.Firewood, clayStore.Store[Goods.Firewood]);
        clayStore.Store.Add(Goods.Clay, 200);
        woodpile.Store.Add(Goods.Firewood, 400);

        int fired = 0;
        for (int tick = 0; tick < 2 * config.TicksPerSeason && fired == 0; tick++)
        {
            loop.StepOnce();
            fired = world.Workplaces.Where(w => w.Kind == JobKind.Potter).Sum(w => w.MadeEverOf(Goods.Bricks) + w.MadeEverOf(Goods.RoofTiles));
        }

        _output.WriteLine($"fired {fired}; the clay in a {clayStore.Kind}, the firewood in a {woodpile.Kind}");
        Assert.True(fired > 0, "The kiln never fired: its clay in one store and its firewood in another.");
    }

    /// <summary>
    /// ⭐ The oven fetches its firing from the nearest woodpile too (the economy review's F1, D1282): Joe's Ravenscar baked 96 loaves and
    /// then none, its flour in one warehouse and its firewood in the other, and with the row's flag 576 and 696. Here the flour sits in a
    /// warehouse that could keep firewood but holds none, the firewood on another store — and it bakes. Red with the flag off the Baker's
    /// row, in the file and in the built-in copy.
    /// </summary>
    [Fact]
    public void ABakeryFetchesItsFiringFromTheWoodpile()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace bakery = FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        StoreBuilding woodpile = world.StoreBuildings.First(s => s.Kind != StoreKind.Market && world.GoodsCatalog.StoredBy(Goods.Firewood, s.Kind));
        StoreBuilding flourStore = WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Warehouse, bakery.Tile);
        Assert.NotSame(woodpile, flourStore);
        Assert.True(world.GoodsCatalog.StoredBy(Goods.Firewood, flourStore.Kind)); // it could keep firewood — it holds none
        flourStore.Store.TryTake(Goods.Firewood, flourStore.Store[Goods.Firewood]);
        foreach (StoreBuilding store in world.StoreBuildings.Where(s => s != flourStore))
        {
            store.Store.TakeAll(Goods.Flour);
        }

        flourStore.Store.Add(Goods.Flour, 200);
        woodpile.Store.Add(Goods.Firewood, 400);
        Assert.Equal(0, woodpile.Store[Goods.Flour]);

        int baked = 0;
        for (int tick = 0; tick < 2 * config.TicksPerSeason && baked == 0; tick++)
        {
            loop.StepOnce();
            baked = world.Workplaces.Where(w => w.Kind == JobKind.Baker).Sum(w => w.MadeEverOf(Goods.Bread));
        }

        _output.WriteLine($"baked {baked}; the flour in a {flourStore.Kind}, the firewood in a {woodpile.Kind}");
        Assert.True(baked > 0, "The bakery never baked: its flour in one store and its firewood in another.");
    }

    /// <summary>
    /// ⭐ A trade that makes two goods is stood down only when both are at their limits (§5.3): a met cut-stone limit leaves the slate to
    /// split. Red with the two-good arm out of <c>LabourQuota.StoppedByAStockLimit</c>.
    /// </summary>
    [Fact]
    public void AMasonIsStoodDownOnlyWhenBothItsGoodsAreAtTheirLimits()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        world.MasonsYardLearned = true;
        FoodChainTests.RaiseA(world, BuildingKind.MasonsYard);
        Assert.True(world.SetStockLimit(Goods.CutStone, 0).Allowed);
        Assert.Null(LabourQuota.WhyTheVillageWantsNone(world, JobKind.Mason));
        Assert.True(world.SetStockLimit(Goods.Slate, 0).Allowed);
        Assert.Equal("the cut stone limit of 0 is met", LabourQuota.WhyTheVillageWantsNone(world, JobKind.Mason));
    }

    // ---------------------------------------------------------------
    //  § The clay pit (§5.3)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A clay pit digs its clay out of the bank — no input taken from any store, twenty a batch, carried in like a quarry's stone. Red
    /// with the dug row's exemption out of <c>FinishABatch</c> (it waits for clay to make clay from), and out of
    /// <c>AStandingShopIsShortOf</c> (a red-check's zero until this asked it, D1255).
    /// </summary>
    [Fact]
    public void AClayPitDigsClayOutOfTheBank()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        world.KilnLearned = true;
        Workplace pit = FoodChainTests.RaiseA(world, BuildingKind.ClayPit);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        FoodChainTests.OnlyOneTradeWorks(world, JobKind.ClayDigger);
        Assert.Null(world.WhyTheBatchWaits(pit));
        Assert.Equal(0, world.HeldAgainstItsLimit(Goods.Clay));
        Assert.False(world.AStandingShopIsShortOf(Goods.Clay, 40)); // a pit takes no clay from a store, so none is carried for it

        for (int tick = 0; tick < config.TicksPerSeason && world.HeldAgainstItsLimit(Goods.Clay) == 0; tick++)
        {
            loop.StepOnce();
        }

        int clay = world.HeldAgainstItsLimit(Goods.Clay);
        _output.WriteLine($"{clay} clay dug by tick {world.Tick}");
        Assert.True(clay > 0, "A staffed clay pit dug nothing.");
        Assert.Equal(0, clay % 20);
    }

    // ---------------------------------------------------------------
    //  § The price (§5.4, calls 5–6)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A site the village raises by itself is priced for what it makes (call 6): until a sawpit and a mason's yard stand the church
    /// is 20 logs and 60 stone and the manor 30 logs and 45 stone — exactly their old prices; with both standing, their own. Red with
    /// <c>until_made</c> unread.
    /// </summary>
    [Fact]
    public void AVillageRaisedSiteIsPricedInWhatTheVillageMakes()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        BuildingRecipe church = world.PricedForTheVillage(BuildingRecipe.For(BuildingKind.Church, world.Config));
        Assert.Equal((20, 60, 0, 0, 0), (church.Of(Goods.Logs), church.Of(Goods.Stone), church.Of(Goods.Planks), church.Of(Goods.CutStone), church.Of(Goods.Slate)));
        BuildingRecipe manor = world.PricedForTheVillage(BuildingRecipe.For(BuildingKind.Manor, world.Config));
        Assert.Equal((30, 45, 0, 0), (manor.Of(Goods.Logs), manor.Of(Goods.Stone), manor.Of(Goods.CutStone), manor.Of(Goods.Bricks)));
        Assert.Equal(church.WorkTicks, BuildingRecipe.For(BuildingKind.Church, world.Config).WorkTicks);

        // ⛔ Learned is not made: the mason's yard is learned by the stone laid (D1266), with nobody to build one but the
        // player — priced in cut stone then, every house rebuild would wait on it (found building these tests).
        world.MasonsYardLearned = true;
        church = world.PricedForTheVillage(BuildingRecipe.For(BuildingKind.Church, world.Config));
        Assert.Equal((20, 60), (church.Of(Goods.Logs), church.Of(Goods.Stone)));

        Workplace yard = FoodChainTests.RaiseA(world, BuildingKind.MasonsYard); // cut stone and slate made; planks not yet
        church = world.PricedForTheVillage(BuildingRecipe.For(BuildingKind.Church, world.Config));
        Assert.Equal((20, 0, 40, 20), (church.Of(Goods.Logs), church.Of(Goods.Stone), church.Of(Goods.CutStone), church.Of(Goods.Slate)));
        yard.Closed = true; // a closed yard makes nothing
        Assert.Equal(60, world.PricedForTheVillage(BuildingRecipe.For(BuildingKind.Church, world.Config)).Of(Goods.Stone));
        yard.Closed = false;

        world.SawpitLearned = true;
        FoodChainTests.RaiseA(world, BuildingKind.Sawpit);
        BuildingRecipe own = BuildingRecipe.For(BuildingKind.Church, world.Config);
        Assert.Same(own, world.PricedForTheVillage(own));
    }

    /// <summary>A repair of a building priced in planks owes a share of them, paid in logs as every repair is (D736).</summary>
    [Fact]
    public void ARepairOfAPlankBuildingIsPaidInLogs()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        BuildingRecipe church = BuildingRecipe.For(BuildingKind.Church, world.Config);
        BuildingRecipe repair = world.RepairRecipeOf(church);
        int pct = world.Config.RepairCostPercent;
        Assert.Equal(Math.Max(1, ((20 * pct) + 99) / 100), repair.Of(Goods.Logs));
        Assert.Equal(0, repair.Of(Goods.Planks));
    }

    // ---------------------------------------------------------------
    //  § The roof (§5.5, call 7)
    // ---------------------------------------------------------------

    /// <summary>The shipped game, fire on, with somebody kept at the builder's hut — `FireTests`' village.</summary>
    private static SimLoop AVillageWithFire()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.EstablishedWithNoFever(), new InMemoryLogSink());
        SimWorld world = loop.World;
        world.SetPinnedTrade(world.Villagers.First(v => v.Alive && v.CanWork), JobKind.Builder);
        for (int i = 0; i < 400 && !world.ABuilderAtWork(); i++)
        {
            loop.Step(1);
        }

        return loop;
    }

    /// <summary>
    /// ⭐ A house re-roofed in slate: offered once slate is made, raised as a builder's site of 3 slate a tile, and once finished it never
    /// burns — no fire may start there and it is never marked at risk — and it is offered no second roof. Red with the roofed buildings
    /// left in <c>WhatCouldBurn</c>, and with <c>LayTheRoof</c> out of the repair's finish.
    /// </summary>
    [Fact]
    public void AHouseRoofedInSlateNeverBurns()
    {
        SimLoop loop = AVillageWithFire();
        SimWorld world = loop.World;
        Household family = world.Households.First(h => h.HasHome && world.LivingMembersOf(h) > 0);
        GridPos site = world.FireSiteOf(family)!.Value;
        Footprint house = world.HomeFootprintOf(family)!.Value;

        Assert.Empty(world.RoofingFor(site, BuildingKind.Home)); // nobody makes a roof yet
        Assert.False(world.Reroof(site, BuildingKind.Home, Goods.Slate).Allowed);
        Assert.Contains("Thatched", world.RoofLineAt(site, BuildingKind.Home), StringComparison.Ordinal);

        world.MasonsYardLearned = true;
        Assert.Empty(world.RoofingFor(site, BuildingKind.Home)); // learned is not made: no yard stands (D1255)
        FoodChainTests.RaiseA(world, BuildingKind.MasonsYard);
        Assert.Equal(new[] { Goods.Slate }, world.RoofingFor(site, BuildingKind.Home));
        Assert.True(world.Reroof(site, BuildingKind.Home, Goods.Slate).Allowed);
        Workplace roofing = world.ReroofingAt(site)!;
        Assert.NotNull(roofing);
        Assert.Equal(3 * house.Width * house.Height, roofing.Construction!.Recipe.Of(Goods.Slate));
        Assert.Empty(world.RoofingFor(site, BuildingKind.Home)); // one roofing at a time
        Assert.Contains("Being roofed in slate", world.RoofLineAt(site, BuildingKind.Home), StringComparison.Ordinal);

        BuildFixtures.StockTheSite(roofing);
        for (int i = 0; i <= roofing.Construction.Recipe.WorkTicks; i++)
        {
            roofing.Construction.Work();
        }

        world.Complete(roofing);
        Assert.Null(world.ReroofingAt(site));
        Assert.Equal((Goods?)Goods.Slate, world.RoofAt(site, BuildingKind.Home));
        Assert.True(family.HasHome);
        Assert.Contains("Roofed in slate — it will never burn.", world.RoofLineAt(site, BuildingKind.Home), StringComparison.Ordinal);
        Assert.Empty(world.RoofingFor(site, BuildingKind.Home));
        Assert.Throws<ArgumentException>(() => world.StartAFire(site));
    }

    /// <summary>
    /// ⭐ A building moved is the same building, its roof with it — the mark carried to where it stands now, none left on the old tile.
    /// Red with <c>CarryTheRoof</c> out of the move's finish.
    /// </summary>
    [Fact]
    public void AMovedBuildingKeepsItsRoof()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        world.SawpitLearned = true;
        Workplace pit = FoodChainTests.RaiseA(world, BuildingKind.Sawpit);
        GridPos from = pit.Tile;
        world.RoofsLaid.Add(new RoofMark(from, BuildingKind.Sawpit, Goods.Slate));

        GridPos? to = null;
        for (int radius = 3; radius < 20 && to is null; radius++)
        {
            for (int dx = -radius; dx <= radius && to is null; dx++)
            {
                var tile = new GridPos(from.X + dx, from.Y + radius);
                if (world.MarkRelocation(from, tile).Allowed)
                {
                    to = tile;
                }
            }
        }

        Assert.NotNull(to);
        Workplace move = world.Workplaces.Single(w => w.Construction?.MovingFrom == from);
        BuildFixtures.StockTheSite(move);
        for (int i = 0; i <= move.Construction!.Recipe.WorkTicks; i++)
        {
            move.Construction.Work();
        }

        world.Complete(move);
        Workplace moved = world.FindWorkplace(pit.Id)!;
        Assert.NotEqual(from, moved.Tile);
        Assert.Equal((Goods?)Goods.Slate, world.RoofAt(moved.Tile, BuildingKind.Sawpit));
        Assert.Null(world.RoofAt(from, BuildingKind.Sawpit));
    }

    /// <summary>
    /// ⭐ A roofing not yet begun gives way to the repair its building needs (found by the measure, D1255): asked while a yard stood, then
    /// the yard closed, the hut wears — and at the season's turn the roofing is called off in words and the repair raised. Red with the
    /// giving-way out of <c>RaiseARepairIfNoneFor</c>: the roofing would stand in the repair's place while the hut wore to a ruin.
    /// </summary>
    [Fact]
    public void AWaitingRoofGivesWayToTheRepair()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village, sink);
        SimWorld world = loop.World;
        int years = world.Config.BuildingWearsInYears + 1;
        loop.Step((world.Config.TicksPerYear * years) + 3);
        world.MasonsYardLearned = true;
        Workplace yard = FoodChainTests.RaiseA(world, BuildingKind.MasonsYard);
        Workplace hut = world.Workplaces.First(w => !w.IsSite && w.Kind == JobKind.Woodcutter);
        BuildingKind kind = world.BuildingKindOf(hut)!.Value;
        Assert.True(world.Reroof(hut.Tile, kind, Goods.Slate).Allowed);
        yard.Closed = true; // nobody makes slate now — the roofing will wait
        Assert.Empty(world.RoofingFor(hut.Tile, kind)); // and nobody could ask one now

        hut.RaisedAtTick = world.Tick - ((ulong)world.Config.BuildingWearsInYears * (ulong)world.Config.TicksPerYear);
        hut.RepairedAtTick = 0;
        Assert.Equal(Condition.Worn, world.ConditionOf(hut));
        Assert.NotNull(world.ReroofingAt(hut.Tile));
        int season = world.Config.TicksPerSeason;
        loop.Step(((season - (int)(world.Tick % (ulong)season)) % season) + 1);

        Assert.Null(world.ReroofingAt(hut.Tile));
        Assert.Equal(new { Repairing = true, RoofsIn = (Goods?)null },
            world.RepairSiteAt(hut.Tile)?.Construction is { } plan ? new { plan.Repairing, plan.RoofsIn } : null);
        Assert.Contains(sink.Entries, e => e.Message.Contains("needs mending before it can be roofed in slate", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ The roofs, the latches and a roofing site are saved and hashed — each only when set — and a roof is forgotten with its building.
    /// </summary>
    [Fact]
    public void TheMaterialsStateIsSavedHashedAndForgotten()
    {
        SimWorld world = SimFactory.CreatePhase0(ShippedConfig.Load(), new InMemoryLogSink()).World;
        ulong before = StateHash.Compute(world);
        world.SawpitLearned = true;
        ulong sawpit = StateHash.Compute(world);
        world.MasonsYardLearned = true;
        ulong yard = StateHash.Compute(world);
        world.KilnLearned = true;
        ulong kiln = StateHash.Compute(world);
        Assert.Equal(4, new[] { before, sawpit, yard, kiln }.Distinct().Count());

        Workplace pit = FoodChainTests.RaiseA(world, BuildingKind.Sawpit);
        FoodChainTests.RaiseA(world, BuildingKind.MasonsYard); // a roof is offered only while its maker stands (D1255)
        FoodChainTests.RaiseA(world, BuildingKind.Kiln);
        ulong unroofed = StateHash.Compute(world);
        SimWorld twin = Reloaded(world);
        Assert.True(world.Reroof(pit.Tile, BuildingKind.Sawpit, Goods.RoofTiles).Allowed);
        ulong roofing = StateHash.Compute(world);
        Assert.NotEqual(unroofed, roofing);
        SimWorld midway = Reloaded(world);
        Assert.Equal((Goods?)Goods.RoofTiles, midway.ReroofingAt(pit.Tile)!.Construction!.RoofsIn);
        Assert.Equal(roofing, StateHash.Compute(midway));

        // The good a roofing lays is a fact of its own: the same site laying slate hashes apart (a red-check's zero, D1255 — the two
        // hashes above part on the new workplace alone, so they could not show it).
        Assert.True(twin.Reroof(pit.Tile, BuildingKind.Sawpit, Goods.Slate).Allowed);
        Assert.NotEqual(roofing, StateHash.Compute(twin));

        Workplace site = world.ReroofingAt(pit.Tile)!;
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        Assert.Equal(new RoofMark(pit.Tile, BuildingKind.Sawpit, Goods.RoofTiles), Assert.Single(world.RoofsLaid));
        ulong roofed = StateHash.Compute(world);
        Assert.NotEqual(unroofed, roofed);

        SimWorld loaded = Reloaded(world);
        Assert.True(loaded.SawpitLearned && loaded.MasonsYardLearned && loaded.KilnLearned);
        Assert.Equal((Goods?)Goods.RoofTiles, loaded.RoofAt(pit.Tile, BuildingKind.Sawpit));
        Assert.Equal(roofed, StateHash.Compute(loaded));

        world.Demolish(world.FindWorkplace(pit.Id)!);
        Assert.Empty(world.RoofsLaid);
    }
    // ---------------------------------------------------------------
    //  §13 — fire, wear and warmth (D1274): each material its own job
    // ---------------------------------------------------------------

    /// <summary>Finish a repair-shaped site at once: its goods brought, its work done, completed.</summary>
    private static void Finish(SimWorld world, Workplace site)
    {
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
    }

    /// <summary>
    /// ⭐ A house roofed in tiles (§13.1) wears a third as fast and still burns: nine years on, the tiled cabin is sound where its
    /// thatched neighbour of the same age is worn, its card says both, and a fire may start there. Then it may be roofed again in slate.
    /// Red with the roof's wear unslowed (<c>RoofLastsAt</c> 100), and with every roof left out of fire again.
    /// </summary>
    [Fact]
    public void ATiledRoofWearsAThirdAsFastAndStillBurns()
    {
        SimWorld world = AVillageWithFire().World;
        Household[] homes = world.Households.Where(h => h.HasHome && world.LivingMembersOf(h) > 0).Take(2).ToArray();
        Assert.Equal(2, homes.Length);
        (Household tiled, Household thatched) = (homes[0], homes[1]);
        GridPos site = world.FireSiteOf(tiled)!.Value;

        (world.MasonsYardLearned, world.KilnLearned) = (true, true);
        FoodChainTests.RaiseA(world, BuildingKind.Kiln);
        Assert.Equal(new[] { Goods.RoofTiles }, world.RoofingFor(site, BuildingKind.Home));
        Assert.True(world.Reroof(site, BuildingKind.Home, Goods.RoofTiles).Allowed);
        Assert.Contains("once it is, it wears a third as fast, but it would burn", world.RoofLineAt(site, BuildingKind.Home), StringComparison.Ordinal);
        Finish(world, world.ReroofingAt(site)!);
        Assert.Equal((Goods?)Goods.RoofTiles, world.RoofAt(site, BuildingKind.Home));
        Assert.Equal("Roofed in roof tiles — it wears a third as fast, but it would burn in a dry summer.", world.RoofLineAt(site, BuildingKind.Home));
        Assert.False(world.RoofNeverBurnsAt(site, BuildingKind.Home));
        Assert.Equal(300, world.RoofLastsAt(site, BuildingKind.Home));

        // Nine years of wear from the roofing's mending, on both houses alike.
        ulong mended = tiled.HomeRepairedAtTick;
        thatched.HomeRaisedAtTick = mended;
        thatched.HomeRepairedAtTick = 0;
        world.Tick = mended + (9UL * (ulong)world.Config.TicksPerYear);
        Assert.Equal(Condition.Worn, world.ConditionOf(thatched));
        Assert.Equal(Condition.Sound, world.ConditionOf(tiled));
        Assert.True(world.WearOf(tiled)!.Value.Percent < world.WearOf(thatched)!.Value.Percent);

        // Tiles to slate, once a yard stands: the roof it has is never offered again.
        Assert.Empty(world.RoofingFor(site, BuildingKind.Home));
        world.MasonsYardLearned = true;
        FoodChainTests.RaiseA(world, BuildingKind.MasonsYard);
        Assert.Equal(new[] { Goods.Slate }, world.RoofingFor(site, BuildingKind.Home));

        world.StartAFire(site); // a tiled house is something a fire may start in
        Assert.Contains(world.FireMarks, m => m.Site == site);
    }

    /// <summary>
    /// ⭐ A brick hearth (§13.2): offered on a cabin once a kiln stands, built of 10 bricks as a repair is, and then the house burns 16
    /// firewood a winter, not 24 — the woodcutters' quota with it (both read <c>WinterFirewoodOf</c>). Saved, loaded and hashed. The manor,
    /// built of bricks, is never offered one. Red with <c>BuildTheHearth</c> out of the repair's finish, and with the hearth unhashed.
    /// </summary>
    [Fact]
    public void ABrickHearthBurnsAThirdLessFirewood()
    {
        SimWorld world = AVillageWithFire().World;
        Household family = world.Households.First(h => h.HasHome && world.LivingMembersOf(h) > 0);
        Assert.Equal(24, world.WinterFirewoodOf(family));
        Assert.False(world.HearthOffered(family)); // nobody makes bricks
        Assert.Null(world.HearthLineOf(family));
        Assert.False(world.BuildAHearth(family).Allowed);

        (world.MasonsYardLearned, world.KilnLearned) = (true, true);
        FoodChainTests.RaiseA(world, BuildingKind.Kiln);
        Assert.True(world.HearthOffered(family));
        Assert.Equal("An open fire — 24 firewood a winter; a brick hearth would burn 16.", world.HearthLineOf(family));
        ulong open = StateHash.Compute(world);

        Assert.True(world.BuildAHearth(family).Allowed);
        Workplace site = world.HearthSiteOf(family)!;
        Assert.Equal(10, site.Construction!.Recipe.Of(Goods.Bricks));
        Assert.False(world.HearthOffered(family)); // one at a time
        Assert.Equal("A brick hearth is being built — then 16 a winter, not 24.", world.HearthLineOf(family));
        Assert.True(Reloaded(world).HearthSiteOf(Reloaded(world).FindHousehold(family.Id)!) is { Construction.BuildsAHearth: true });

        Finish(world, site);
        Assert.True(family.BrickHearth);
        Assert.Null(world.HearthSiteOf(family));
        Assert.Equal(16, world.WinterFirewoodOf(family));
        Assert.Equal("A brick hearth — 16 firewood a winter.", world.HearthLineOf(family));
        Assert.False(world.HearthOffered(family));

        ulong hearthed = StateHash.Compute(world);
        SimWorld loaded = Reloaded(world);
        Assert.True(loaded.FindHousehold(family.Id)!.BrickHearth);
        Assert.Equal(hearthed, StateHash.Compute(loaded));
        family.BrickHearth = false;
        Assert.NotEqual(hearthed, StateHash.Compute(world));
        Assert.NotEqual(open, hearthed);

        // The manor keeps its bricks: it is built of them, and has its hearth.
        Assert.True(world.BuiltWithItsHearth(BuildingKind.Manor));
        Assert.False(world.BuiltWithItsHearth(BuildingKind.Cottage));
        Assert.False(world.BuiltWithItsHearth(BuildingKind.Home));
    }

    /// <summary>
    /// ⭐ A hearth not yet begun gives way to the repair its house needs (§13.2), as a roofing does: asked while a kiln stood, the kiln
    /// closed, the house worn — and at the season's walk the hearth is called off and the repair raised. Red with the hearth's arm out
    /// of <c>RaiseARepairIfNoneFor</c>.
    /// </summary>
    [Fact]
    public void AWaitingHearthGivesWayToTheRepair()
    {
        SimWorld world = AVillageWithFire().World;
        Household family = world.Households.First(h => h.HasHome && world.LivingMembersOf(h) > 0);
        GridPos site = world.FireSiteOf(family)!.Value;
        (world.MasonsYardLearned, world.KilnLearned) = (true, true);
        Workplace kiln = FoodChainTests.RaiseA(world, BuildingKind.Kiln);
        Assert.True(world.BuildAHearth(family).Allowed);
        kiln.Closed = true; // nobody fires bricks now — the hearth will wait

        world.Tick += 9UL * (ulong)world.Config.TicksPerYear;
        family.HomeRaisedAtTick = world.Tick - (9UL * (ulong)world.Config.TicksPerYear);
        family.HomeRepairedAtTick = 0;
        Assert.Equal(Condition.Worn, world.ConditionOf(family));
        Assert.NotNull(world.HearthSiteOf(family));
        world.TendWhatStands();

        Assert.Null(world.HearthSiteOf(family));
        Assert.Equal(new { Repairing = true, BuildsAHearth = false },
            world.RepairSiteAt(site)?.Construction is { } plan ? new { plan.Repairing, plan.BuildsAHearth } : null);
    }

    /// <summary>
    /// ⭐ The forge fetches its firing from the nearest woodpile (§13.4, Joe's <i>"yes, forge does burn firewood"</i>): the iron in a
    /// warehouse that keeps no firewood, the firewood in another store, and the smith forges — the iron from the one, the firewood from
    /// the other. Red with <c>firing_from_the_woodpile</c> off the iron tools' row (the old "both in one store").
    /// </summary>
    [Fact]
    public void TheForgeFetchesItsFiringFromTheWoodpile()
    {
        SimConfig config = VillageFixtures.Village;
        Assert.True(config.GoodsCatalog[(int)Goods.IronTools]!.FiringFromTheWoodpile);
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace smithy = ToolsTests.RaiseASmithy(world);
        ToolsTests.KeepTheVillageWarmAndFed(world);
        ToolsTests.OnlyASmithWorks(world);
        Assert.True(world.SetForgeGood(smithy, Goods.IronTools).Allowed);

        StoreBuilding woodpile = world.StoreBuildings.First(s => s.Kind != StoreKind.Market && world.GoodsCatalog.StoredBy(Goods.Firewood, s.Kind));
        StoreBuilding ironmonger = WorkshopTests.RaiseAStoreBeside(world, BuildingKind.Warehouse, smithy.Tile);
        Assert.NotSame(woodpile, ironmonger);
        ironmonger.Store.TryTake(Goods.Firewood, ironmonger.Store[Goods.Firewood]); // it could keep firewood — it holds none
        ironmonger.Store.Add(Goods.Iron, 40);
        woodpile.Store.Add(Goods.Firewood, 400);

        Assert.Null(world.WhyTheForgeIsCold(smithy));
        Assert.Same(ironmonger, world.NearestStoreForTheForge(smithy.Tile, Goods.IronTools));
        Assert.Same(woodpile, world.FiringForTheForge(smithy.Tile, Goods.IronTools, ironmonger));

        for (int tick = 0; tick < 2 * config.TicksPerSeason && world.ToolsEverForged == 0; tick++)
        {
            loop.StepOnce();
        }

        Assert.True(world.ToolsEverForged > 0, "The smith forged nothing with the iron and the firewood in two stores.");
        Assert.True(ironmonger.Store[Goods.Iron] < 40);
    }

    /// <summary>
    /// A roof does something, and only a roof says what (§13.1); a forge fired from the woodpile burns firewood (§13.4). Red with
    /// each refusal out of <c>SimConfig.Validate</c>.
    /// </summary>
    [Fact]
    public void ARoofThatDoesNothingOrAForgeWithNoFireIsRefused()
    {
        SimConfig shipped = ShippedConfig.Load();
        GoodRow[] With(Goods goods, Func<GoodRow, GoodRow> change) =>
            shipped.GoodsCatalog.Select(r => r.Id == (int)goods ? change(r) : r).ToArray();

        var idle = Assert.Throws<SimConfigException>(() => (shipped with { GoodsList = With(Goods.RoofTiles, r => r with { RoofLastsPercent = 100 }) }).Validate());
        Assert.Contains("a roof that does nothing", idle.Message, StringComparison.Ordinal);
        var notARoof = Assert.Throws<SimConfigException>(() => (shipped with { GoodsList = With(Goods.Bricks, r => r with { RoofNeverBurns = true }) }).Validate());
        Assert.Contains("is no roof", notARoof.Message, StringComparison.Ordinal);
        var cold = Assert.Throws<SimConfigException>(() => (shipped with { GoodsList = With(Goods.Tools, r => r with { FiringFromTheWoodpile = true }) }).Validate());
        Assert.Contains("forges from no firewood", cold.Message, StringComparison.Ordinal);
        var warm = Assert.Throws<SimConfigException>(() => (shipped with { HearthSavesPercent = 100 }).Validate());
        Assert.Contains("hearth_saves_percent", warm.Message, StringComparison.Ordinal);
    }
}

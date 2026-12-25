using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ 7C, the orchard — <c>specs/orchards-bees.md</c> §5.1–§5.4 (Joe's six calls, D1236: <i>"All as recommended"</i>). Learned at a
/// forager's find; planted once by the farmers; bears from twenty years on; picked each autumn; untouched by the field year, the
/// dry year and blight, because its trees stand on ground of their own.
/// </summary>
public sealed class OrchardTests
{
    private const int Wheat = 1;
    private const int Apples = 3;
    private const int Pears = 4;

    private readonly ITestOutputHelper _output;

    public OrchardTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    /// <summary>
    /// The fixture with trees that bear in their second year — a tree's age is a year number, and a village in its first year
    /// cannot hold a tree planted twenty years before it. The wait is the row's (`bears_after_years`), never typed in the sim.
    /// </summary>
    private static SimConfig Quick => Config with
    {
        Crops = Config.Crops.Select(c => c.IsTree ? c with { BearsAfterYears = 1 } : c).ToArray(),
    };

    /// <summary>Into the second year's summer — the first in which a tree planted in Year 1 can bear (<see cref="Quick"/>).</summary>
    private static void StepIntoTheSecondSummer(SimLoop loop)
    {
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        Assert.Equal(2, loop.World.Clock.Year);
    }

    private static SimLoop Loop(SimConfig config, ISimLogger? sink = null) =>
        SimFactory.CreatePhase0(config, sink ?? new InMemoryLogSink());

    /// <summary>An orchard raised on clear ground near the village, the orchard learned first.</summary>
    internal static Workplace RaiseAnOrchard(SimWorld world)
    {
        world.OrchardLearned = true;
        GridPos where = FarmFixtures.ClearGroundNear(world);
        Assert.True(world.Mark(BuildingKind.Orchard, where).Allowed, $"Could not mark an orchard at {where}.");
        Workplace site = Assert.Single(world.Workplaces, w => w.Construction?.Kind == BuildingKind.Orchard);
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        GridPos stood = site.Tile;
        world.Complete(site);
        return Assert.Single(world.Workplaces, w => SimWorld.IsOrchard(w) && w.Tile == stood && !w.IsSite);
    }

    /// <summary>
    /// Every tile of the orchard's ground with a tree on it, planted in <paramref name="plantedIn"/> — those its farmers had
    /// planted already included, re-dated, so the list is every tree the orchard holds.
    /// </summary>
    internal static List<GridPos> PlantEveryTile(SimWorld world, Workplace orchard, int plantedIn, int crop = Apples)
    {
        var planted = new List<GridPos>();
        foreach (int index in world.Zones.WorkGroundOf(orchard.Id))
        {
            GridPos at = world.Zones.PositionOf(index);
            if (world.PlantFruitTree(at, crop) || SimWorld.IsFruitTree(world.Map.TerrainAt(at)))
            {
                world.Map.SetCrop(at, (byte)crop);
                world.Map.SetPlantedYear(at, plantedIn);
                planted.Add(at);
            }
        }

        return planted;
    }

    // ---------------------------------------------------------------
    //  §5.4 — learning it
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ §5.4 (call 2): the orchard is learned at the number of forage gathered — one short is not, the next is, once; the moment
    /// names the forager; the bar's sentence reads the count; Lore reads the counter and the knob.
    /// </summary>
    [Fact]
    public void TheOrchardIsLearnedAtTheNumberOfForageGathered()
    {
        // ⚠️ A knob that is not the default (11, not 25,000), so a mutant reading a constant goes red.
        SimConfig config = Config with { BarleyUnlockForage = 5, OrchardUnlockForage = 11 };
        SimWorld world = Loop(config).World;
        Villager forager = world.Villagers.First(v => v.Alive);

        world.Foraged(10, forager);
        Assert.False(world.OrchardLearned, "One short and the orchard was known.");
        string? notYet = world.WhyNotYet(BuildingKind.Orchard);
        _output.WriteLine(notYet);
        Assert.Contains("gathered 11 from the wild (10 so far)", notYet, StringComparison.Ordinal);
        Assert.Equal(notYet, world.WhyCannotGrow(Apples));

        world.Moments.Clear();
        world.Foraged(1, forager);
        Assert.True(world.OrchardLearned);
        Assert.Null(world.WhyNotYet(BuildingKind.Orchard));
        Assert.Null(world.WhyCannotGrow(Apples));
        Moment learned = Assert.Single(world.Moments);
        _output.WriteLine($"{learned.Title}: {learned.Body}");
        Assert.Contains(forager.FullName, learned.Body, StringComparison.Ordinal);
        Assert.Contains("graft cut from a wild apple tree", learned.Body, StringComparison.Ordinal);

        // ⭐ And the apiary with it, and what the bees are worth, with the numbers (Joe, playing 7C: the window named the orchard alone).
        Assert.Contains($"an apiary with a beekeeper makes honey, and fields and orchards within {world.Config.BeesReachTiles} tiles of it "
            + $"bear {world.Config.BeesBonusPercent}% more", learned.Body, StringComparison.Ordinal);
        Assert.Contains("bear 20 years after", learned.Body, StringComparison.Ordinal);

        world.Foraged(10, forager);
        Assert.Single(world.Moments);

        TechNodeRow node = Assert.Single(config.TechNodeRows, n => n.Id == "orchard");
        Assert.Equal(BuildingKind.Orchard, node.Unlocks);
        Assert.Equal(TechCondition.OrchardForage, node.Condition);
        Assert.Equal((21, 11), TechTree.ProgressOf(world, TechCondition.OrchardForage));
        Assert.Equal(TechState.Known, TechTree.StateOf(world, node).State);
        Assert.True(TechTree.IntroducesTheMap(TechCondition.OrchardForage));
    }

    /// <summary>⭐ Joe's year (D1382, *"year 30"*): the shipped number, and the code's own default beside it.</summary>
    [Fact]
    public void JoesOrchardYearShips()
    {
        Assert.Equal(25_000, ShippedConfig.Load().OrchardUnlockForage);
        Assert.Equal(25_000, new SimConfig().OrchardUnlockForage);
    }

    /// <summary>⭐ A village that learned the orchard before the number went up keeps it, though its count is under the new one (D1382).</summary>
    [Fact]
    public void AVillageThatHasTheOrchardKeepsItWhenTheNumberGoesUp()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load() with { OrchardUnlockForage = 11 }, new InMemoryLogSink());
        loop.World.Foraged(11, null);
        Assert.True(loop.World.OrchardLearned);
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-24 12:00", "test");

        SimWorld loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), ShippedConfig.Load(), null).World;
        Assert.True(loaded.ForagedEver < loaded.Config.OrchardUnlockForage);
        Assert.True(loaded.IsUnlocked(BuildingKind.Orchard));
        Assert.True(loaded.IsUnlocked(BuildingKind.Apiary));
        loaded.Foraged(1, null);
        Assert.True(loaded.OrchardLearned);
    }

    /// <summary>
    /// ⭐ §7: the shipped village founds with no limit on any fruit — a limit is mixed, and a village that never plants an orchard
    /// holds none — and the starting 2,000 is set the day the orchard is learned, never over one the player typed.
    /// </summary>
    [Fact]
    public void TheFruitsLimitsWaitForTheOrchard()
    {
        SimConfig config = ShippedConfig.Load() with { OrchardUnlockForage = 3 };
        SimWorld world = Loop(config).World;
        Assert.Null(world.StockLimits.For(Goods.Apples));
        Assert.Null(world.StockLimits.For(Goods.Pears));
        Assert.Null(world.StockLimits.For(Goods.Cherries));
        Assert.Equal(2000, world.StockLimits.For(Goods.Barley));
        Assert.False(world.KnowsOf(Goods.Apples), "Apples were known before the orchard.");

        world.StockLimits.Set(Goods.Pears, 7);
        world.Foraged(3);
        Assert.True(world.OrchardLearned);
        Assert.Equal(2000, world.StockLimits.For(Goods.Apples));
        Assert.Equal(7, world.StockLimits.For(Goods.Pears));
        Assert.Equal(2000, world.StockLimits.For(Goods.Cherries));
        Assert.True(world.KnowsOf(Goods.Apples));
    }

    // ---------------------------------------------------------------
    //  §5.1, §9 — what an orchard grows
    // ---------------------------------------------------------------

    /// <summary>⭐ §9: a new orchard grows apples; it refuses a grain and a farm refuses a fruit, each with its sentence.</summary>
    [Fact]
    public void AnOrchardPlantsTreesAndAFarmSowsFields()
    {
        SimWorld world = Loop(Config).World;
        Workplace orchard = RaiseAnOrchard(world);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        Assert.Equal(Apples, orchard.Grows);
        Assert.Equal(Wheat, farm.Grows);

        PlacementVerdict grain = world.SetGrows(orchard, Wheat);
        _output.WriteLine(grain.Reason);
        Assert.False(grain.Allowed);
        Assert.Contains("plants fruit trees", grain.Reason, StringComparison.Ordinal);

        PlacementVerdict fruit = world.SetGrows(farm, Pears);
        _output.WriteLine(fruit.Reason);
        Assert.False(fruit.Allowed);
        Assert.Contains("planted at an orchard", fruit.Reason, StringComparison.Ordinal);

        Assert.True(world.SetGrows(orchard, Pears).Allowed);
        Assert.Equal(Pears, orchard.Grows);
        Assert.Equal(Wheat, farm.Grows);
    }

    // ---------------------------------------------------------------
    //  §5.2 — planting
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ §5.2: a farmer of an orchard plants its painted ground in spring — a tree a tile, carrying the fruit and the year — and
    /// once every tile holds a tree the orchard asks for no hands and offers no work until its trees bear.
    /// </summary>
    [Fact]
    public void AFarmerPlantsTheOrchardOnceInSpring()
    {
        SimLoop loop = Loop(Config);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        Assert.True(world.SetGrows(orchard, Pears).Allowed);
        int ground = FarmFixtures.GiveItGround(world, orchard, reach: 2);
        FarmFixtures.PinAFarmhand(world, orchard);

        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        loop.Step(Config.TicksPerSeason - 2);
        List<GridPos> trees = world.Zones.WorkGroundOf(orchard.Id).Select(world.Zones.PositionOf)
            .Where(t => world.Map.TerrainAt(t) == Terrain.Orchard).ToList();
        _output.WriteLine($"{world.Clock.SeasonAndYear()}: {trees.Count} of {ground} tiles planted");
        Assert.True(trees.Count >= ground / 2, $"A spring planted {trees.Count} of {ground} tiles.");
        Assert.All(trees, t => Assert.Equal((byte)Pears, world.Map.CropAt(t)));
        Assert.All(trees, t => Assert.Equal(world.Clock.Year, world.Map.PlantedYearAt(t)));
        Assert.All(trees, t => Assert.Equal(world.Clock.Year + 20, world.BearsFromYear(t)));

        // Every tile planted (posed, to stop waiting on the spring's last days): nothing left to plant, nothing to pick.
        PlantEveryTile(world, orchard, world.Clock.Year, Pears);
        Assert.Null(world.NextFieldToWork(orchard, orchard.Tile));
        Assert.Equal(0, world.FarmerSeatsWithGroundToWork());
        Assert.False(world.PlantFruitTree(trees[0], Apples), "A tree was planted over a tree.");
        Assert.Equal((byte)Pears, world.Map.CropAt(trees[0]));
    }

    /// <summary>§5.2: an orchard plants nothing in summer — planting is spring's, as sowing is.</summary>
    [Fact]
    public void AnOrchardPlantsNothingInSummer()
    {
        SimLoop loop = Loop(Config);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        FarmFixtures.StepToTheStartOf(loop, Season.Summer);
        Assert.Null(world.NextFieldToWork(orchard, orchard.Tile));
        Assert.Equal(0, world.FarmerSeatsWithGroundToWork());
    }

    // ---------------------------------------------------------------
    //  §5.2 — bearing, picking, the winter
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ §5.2 (call 1): at the autumn's ripening a tree twenty years planted bears and one nineteen does not; the first fruit is
    /// a moment naming the year the oldest was planted, said once — the next autumn's fruit is no first.
    /// </summary>
    [Fact]
    public void ATreeBearsFromItsTwentiethYearAndTheFirstFruitIsSaidOnce()
    {
        SimLoop loop = Loop(Quick);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        StepIntoTheSecondSummer(loop);
        List<GridPos> trees = PlantEveryTile(world, orchard, plantedIn: 1);
        GridPos young = trees[0];
        world.Map.SetPlantedYear(young, 2);
        const int planted = 1;

        int moments = world.Moments.Count;
        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Assert.Equal(Terrain.Orchard, world.Map.TerrainAt(young));
        Assert.All(trees.Skip(1), t => Assert.Equal(Terrain.Fruiting, world.Map.TerrainAt(t)));
        Moment first = Assert.Single(world.Moments.Skip(moments), m => m.Title.Contains("first apples", StringComparison.Ordinal));
        _output.WriteLine($"{first.Title}: {first.Body}");
        Assert.Contains($"planted in Year {planted}, a year ago", first.Body, StringComparison.Ordinal);

        moments = world.Moments.Count;
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Assert.Equal(Terrain.Fruiting, world.Map.TerrainAt(young));
        Assert.DoesNotContain(world.Moments.Skip(moments), m => m.Title.Contains("first", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ §5.2 (call 6): a tree in fruit is picked for <c>fruit_yield_per_tile</c> — never the field's crop yield — back to a
    /// standing tree, its year kept; the orchard asks for its hands while fruit hangs.
    /// </summary>
    [Fact]
    public void ATreeInFruitIsPickedForTheFruitsYield()
    {
        // ⚠️ The two yields far apart, so a pick read off the field's number is seen at once.
        SimConfig config = Quick with { FruitYieldPerTile = 31, CropYieldPerTile = 1000 };
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        FarmFixtures.PinAFarmhand(world, orchard);
        StepIntoTheSecondSummer(loop);
        List<GridPos> trees = PlantEveryTile(world, orchard, plantedIn: 1);
        const int planted = 1;

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Assert.True(world.FarmerSeatsWithGroundToWork() > 0, "Fruit hung and the orchard asked for nobody.");
        loop.Step(config.TicksPerSeason - 4);

        int picked = trees.Count(t => world.Map.TerrainAt(t) == Terrain.Orchard);
        int apples = world.FoodEverProducedOf(Goods.Apples);
        _output.WriteLine($"{world.Clock.SeasonAndYear()}: {picked} of {trees.Count} trees picked, {apples} apples");
        Assert.True(picked > 0, "An autumn passed and no tree was picked.");
        Assert.InRange(apples, picked * 31 / 2, picked * 31 * 3 / 2);
        Assert.Equal(0, world.FoodEverProducedOf(Goods.Wheat));
        Assert.All(trees, t => Assert.Equal(planted, world.Map.PlantedYearAt(t)));
        Assert.All(trees, t => Assert.Equal((byte)Apples, world.Map.CropAt(t)));
    }

    /// <summary>
    /// ⭐ §5.7: a tree picked within the bees' reach, its apiary kept, bears the bees' share more. The share made 100% here so the
    /// pick reads apart from any tool's (a stone tool's is 20%); red with the bees left out of the reaping.
    /// </summary>
    [Fact]
    public void ATreePickedWithinTheBeesReachBearsTheirShareMore()
    {
        SimConfig config = Quick with { FruitYieldPerTile = 31, BeesBonusPercent = 100, BeesReachTiles = 200 };
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        Villager farmhand = FarmFixtures.PinAFarmhand(world, orchard);
        Workplace apiary = FoodChainTests.RaiseA(world, BuildingKind.Apiary);
        world.SetPinnedTrade(world.Villagers.First(v => v.Alive && v.CanWork && v.Id != farmhand.Id), JobKind.Beekeeper);
        // ⚠️ KEPT WARM AND FED (D1355): the pinned beekeeper is the pose, and when the houses moved off other buildings' ground
        // (D1355) the one pinned froze in the first winter and the apiary stood unkept — the claim is the bees' share, not a winter.
        ToolsTests.KeepTheVillageWarmAndFed(world);
        StepIntoTheSecondSummer(loop);
        List<GridPos> trees = PlantEveryTile(world, orchard, plantedIn: 1);

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        loop.Step(config.TicksPerSeason - 4);

        int picked = trees.Count(t => world.Map.TerrainAt(t) == Terrain.Orchard);
        int apples = world.FoodEverProducedOf(Goods.Apples);
        _output.WriteLine($"{world.Clock.SeasonAndYear()}: {picked} of {trees.Count} trees picked, {apples} apples; apiary keepers {apiary.WorkerIds.Count}");
        Assert.True(picked > 0, "An autumn passed and no tree was picked.");
        Assert.True(world.IsBeeReached(trees[0]), "The pose needs the trees within a kept apiary's reach.");
        Assert.True(apples >= picked * 62, $"{picked} trees picked within the bees' reach gave {apples}, under {picked * 62}.");
    }

    /// <summary>
    /// ⭐ D1237 (Joe: <i>"is 'tilled soil' look the intention?"</i> — <i>"Leave it grass"</i>): an orchard's painted ground is never
    /// ploughed — grass stays grass and a seedling on it is pulled up to grass — where a farm's beside it is tilled to field.
    /// </summary>
    [Fact]
    public void AnOrchardsGroundIsNeverTilled()
    {
        SimWorld world = Loop(Config).World;
        Workplace orchard = RaiseAnOrchard(world);
        Assert.True(FarmFixtures.GiveItGround(world, orchard, reach: 2) > 0);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        Assert.True(FarmFixtures.GiveItGround(world, farm, reach: 2) > 0);

        List<GridPos> ground = world.Zones.WorkGroundOf(orchard.Id).Select(world.Zones.PositionOf).Distinct().ToList();
        Assert.All(ground, t => Assert.Equal(Terrain.Grass, world.Map.TerrainAt(t)));
        Assert.Contains(world.Zones.WorkGroundOf(farm.Id).Select(world.Zones.PositionOf), t => world.Map.TerrainAt(t) == Terrain.Field);

        // A seedling come up on it afterwards is pulled up to grass, not to field.
        GridPos seedling = ground[0];
        world.SetTerrain(seedling, Terrain.Sapling);
        Assert.True(world.Plough(seedling));
        Assert.Equal(Terrain.Grass, world.Map.TerrainAt(seedling));
    }

    /// <summary>⛔ §5.2: a tree's yield takes no crop rotation — resting a field one year in three is not a tree's.</summary>
    [Fact]
    public void AFruitTreeTakesNoCropRotation()
    {
        SimConfig config = ShippedConfig.Load();
        SimWorld world = Loop(config).World;
        int rotation = world.TechniquesCatalog.FromSkill(world.SkillGrownBy(JobKind.Farmer)!.Id);
        int crop = world.CropYield();
        world.KnowledgeStates[rotation] = KnowledgeState.Known;
        Assert.True(world.CropYield() > crop, "The pose needs rotation to raise the field's yield.");
        Assert.Equal(config.FruitYieldPerTile, world.FruitYield());
    }

    /// <summary>§5.2: a met fruit limit holds the picking — no tile offered, no hands asked — and the trees stand in fruit.</summary>
    [Fact]
    public void AMetFruitLimitHoldsThePicking()
    {
        SimLoop loop = Loop(Quick);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        StepIntoTheSecondSummer(loop);
        PlantEveryTile(world, orchard, plantedIn: 1);
        world.StockLimits.Set(Goods.Apples, 0);

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Assert.True(world.TreesInFruitOn(orchard) > 0);
        Assert.Null(world.NextFieldToWork(orchard, orchard.Tile));
        Assert.Equal(0, world.FarmerSeatsWithGroundToWork());
        Assert.Equal(Goods.Apples, world.GrainHeldBackAt(orchard));
    }

    /// <summary>⭐ §5.2: fruit nobody picks falls at winter, one line — every tree back to standing, its fruit and year kept.</summary>
    [Fact]
    public void UnpickedFruitFallsAtWinterAndTheTreesStand()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = Loop(Quick, sink);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        StepIntoTheSecondSummer(loop);
        List<GridPos> trees = PlantEveryTile(world, orchard, plantedIn: 1);
        const int planted = 1;
        world.StockLimits.Set(Goods.Apples, 0);

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        Assert.Equal(trees.Count, world.TreesInFruitOn(orchard));
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        loop.Step(world.Config.TicksPerSeason / 2);

        Assert.All(trees, t => Assert.Equal((Terrain.Orchard, (byte)Apples, planted),
            (world.Map.TerrainAt(t), world.Map.CropAt(t), world.Map.PlantedYearAt(t))));
        LogEntry fell = Assert.Single(sink.Entries, e => e.Message.Contains("fell unpicked", StringComparison.Ordinal));
        _output.WriteLine(fell.Message);
        Assert.Contains($"The fruit of {trees.Count} trees fell unpicked", fell.Message, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  §2, §5.2 — the field year, the dry year and blight never touch a tree
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ §5.2, §9 (D1010): a dry autumn withers ripe field tiles beyond water and no tree; blight blackens a crop's ripe tiles and
    /// no tree; the trees bear whole beside both.
    /// </summary>
    [Fact]
    public void TheDryYearAndBlightTakeFieldsAndNeverATree()
    {
        SimConfig config = Quick with
        {
            DroughtAfterHarvests = 3, DroughtWellReachTiles = 0, DroughtRiverReachTiles = 0, DroughtWithersPercent = 100,
            BlightAfterHarvests = 3,
        };
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, reach: 2);

        // ⚠️ An orchard's painted ground is grass until its trees go in (D1237: never tilled), so it holds no field tile for a dry
        // year's line to count; the orchard's own guard is a second door, posed here before any tree with the dry year under way.
        world.NextDryYear = world.Clock.Year;
        world.DryYearToldFor = world.Clock.Year;
        Assert.True(world.DryYearNow);
        Assert.NotNull(world.DryYearLineFor(farm));
        Assert.Null(world.DryYearLineFor(orchard));
        (world.NextDryYear, world.DryYearToldFor) = (0, 0);

        StepIntoTheSecondSummer(loop);
        FarmFixtures.SowEveryTileOf(world, farm);
        List<GridPos> trees = PlantEveryTile(world, orchard, plantedIn: 1);
        world.HarvestsRipened = 3;
        world.NextDryYear = world.Clock.Year;
        world.DryYearToldFor = world.Clock.Year;

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);
        _output.WriteLine($"{world.WitheredTiles.Count} field tiles withered; {world.TreesInFruitOn(orchard)} of {trees.Count} trees in fruit");
        Assert.True(world.WitheredTiles.Count > 0, "The pose needs a dry year that withers the field.");
        Assert.All(world.WitheredTiles, t => Assert.DoesNotContain(t, trees));
        Assert.Equal(trees.Count, world.TreesInFruitOn(orchard));
        Assert.Null(world.DryYearLineFor(orchard));
        Assert.Null(world.BlightLineFor(orchard));

        // ⚠️ And a blight foretold, the farm told and the orchard not — the blight's warning is read off the farm's card, never its
        // ground, so without the orchard's own guard the card would say "this farm's apples will stand" (red-checked, D1236).
        world.NextBlightYear = world.Clock.Year + 1;
        world.BlightToldFor = world.NextBlightYear;
        world.BlightCrop = farm.Grows;
        Assert.True(world.BlightForetold);
        Assert.NotNull(world.BlightLineFor(farm));
        Assert.Null(world.BlightLineFor(orchard));
    }

    // ---------------------------------------------------------------
    //  §9 — grubbing up
    // ---------------------------------------------------------------

    /// <summary>⭐ §9: ground taken back from under a tree is grass again — the fruit and the year forgotten — and the sentence says so.</summary>
    [Fact]
    public void UnpaintingATreeGrubsItUp()
    {
        SimWorld world = Loop(Config).World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        List<GridPos> trees = PlantEveryTile(world, orchard, plantedIn: 4);
        GridPos tree = trees[0];
        Assert.StartsWith("An apple tree, planted in Year", world.SayTheTree(tree), StringComparison.Ordinal);

        Assert.True(world.EraseWorkGround(orchard, tree));
        Assert.Equal((Terrain.Grass, (byte)0, 0), (world.Map.TerrainAt(tree), world.Map.CropAt(tree), world.Map.PlantedYearAt(tree)));
        Assert.Null(world.SayTheTree(tree));
        Assert.Equal("3 apple trees grubbed up at Orchard 1 — planted in Year 4.",
            world.SayGrubbedUp(orchard, 3, Apples, 4).Replace(orchard.Name, "Orchard 1", StringComparison.Ordinal));
    }

    /// <summary>§4.2: the card counts the trees by fruit and says when they bear, in how many years.</summary>
    [Fact]
    public void TheCardCountsTheTreesAndTheYearsToTheirFruit()
    {
        SimWorld world = Loop(Config).World;
        Workplace orchard = RaiseAnOrchard(world);
        Assert.Null(world.SayTheTrees(orchard));
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        List<GridPos> trees = PlantEveryTile(world, orchard, world.Clock.Year);
        string said = world.SayTheTrees(orchard)!;
        _output.WriteLine(said);
        Assert.Equal(
            $"{trees.Count} apple trees planted in Year {world.Clock.Year} — they bear from Year {world.Clock.Year + 20}, in 20 years.",
            said);
    }

    // ---------------------------------------------------------------
    //  §7 — the hash and the save
    // ---------------------------------------------------------------

    /// <summary>§7: the planting year is in the fingerprint only where a tree stands; the latch is too, only when learned.</summary>
    [Fact]
    public void ATreesYearAndTheLatchAreInTheFingerprintOnlyWhenSet()
    {
        SimWorld world = Loop(Config).World;
        ulong before = StateHash.Compute(world);

        world.OrchardLearned = true;
        ulong learned = StateHash.Compute(world);
        Assert.NotEqual(before, learned);

        var at = FarmFixtures.ClearGroundNear(world);
        world.Map.SetPlantedYear(at, 7);
        Assert.NotEqual(learned, StateHash.Compute(world));
        world.Map.SetPlantedYear(at, 0);
        Assert.Equal(learned, StateHash.Compute(world));

        world.OrchardLearned = false;
        Assert.Equal(before, StateHash.Compute(world));
    }

    /// <summary>§7: the trees, their years and the latch survive the round trip to the same hash, and play on alike a season.</summary>
    [Fact]
    public void TheOrchardSurvivesASave()
    {
        SimLoop loop = Loop(Config);
        SimWorld world = loop.World;
        Workplace orchard = RaiseAnOrchard(world);
        FarmFixtures.GiveItGround(world, orchard, reach: 2);
        List<GridPos> trees = PlantEveryTile(world, orchard, plantedIn: 12, Pears);
        Assert.True(world.SetGrows(orchard, Pears).Allowed);

        SimLoop loaded = Reload(loop);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
        Assert.True(loaded.World.OrchardLearned);
        Assert.All(trees, t => Assert.Equal(12, loaded.World.Map.PlantedYearAt(t)));
        Assert.True(SimWorld.IsOrchard(loaded.World.Workplaces.Single(w => w.Id == orchard.Id)));

        loop.Step(Config.TicksPerSeason);
        loaded.Step(Config.TicksPerSeason);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded.World));
    }

    /// <summary>§7: a save with no orchard writes no planting years and no latch — it reads as one from before orchards.</summary>
    [Fact]
    public void ASaveWithNoOrchardWritesNeitherKey()
    {
        SimLoop loop = Loop(Config);
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-15 12:00", "test");
        string text = SaveFile.TextOf(document);
        Assert.DoesNotContain("\"planted_years\": \"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"orchard_learned\": true", text, StringComparison.Ordinal);

        SimLoop loaded = SaveGame.Load(JsonNode.Parse(text)!.AsObject(), loop.World.Config, null);
        Assert.False(loaded.World.OrchardLearned);
        Assert.All(loaded.World.Map.PlantedYears, y => Assert.Equal(0, y));
    }

    private static SimLoop Reload(SimLoop loop)
    {
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-15 12:00", "test");
        return SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config, null);
    }
}

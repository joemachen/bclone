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
/// ⭐ W9, PAVING (`specs/paving.md`, `DESIGN.md §2.6`) — <b>the player's half of desire paths</b>: the village wears its paths
/// in, and the player lays stone over the ones it proved it walks.
/// </summary>
/// <remarks>
/// Joe's already (A334–A338): gravel once a quarry stands, cobble once the village has a master builder; a stretch is staked
/// out and a builders' site its stone is hauled to lays it. Everything else here was <b>assumed overnight, his to overrule</b>
/// (`paving.md §6`): the costs, the brush's ground, the stretches, the order, taking a road up.
/// </remarks>
public sealed class PavingTests
{
    private readonly ITestOutputHelper _output;

    public PavingTests(ITestOutputHelper output) => _output = output;

    private static SimLoop ALoop(SimConfig? config = null) =>
        SimFactory.CreatePhase0(config ?? VillageFixtures.Village, new InMemoryLogSink());

    private const string NotWalked = "Only a worn path is paved";

    /// <summary>
    /// A straight lane of <paramref name="length"/> open tiles near the founding site — every tile refused only because nobody
    /// has worn a path there yet, so wearing one is all the pose has to do.
    /// </summary>
    private static List<GridPos> ALane(SimWorld world, int length) => ABlock(world, length, 1);

    /// <summary>A block of open tiles, <paramref name="width"/> by <paramref name="height"/>, row by row — the lane's rule.</summary>
    private static List<GridPos> ABlock(SimWorld world, int width, int height)
    {
        GridPos from = world.Map.FoundingSite;
        for (int radius = 2; radius < 40; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var block = Enumerable.Range(0, height)
                        .SelectMany(y => Enumerable.Range(0, width).Select(x => new GridPos(from.X + dx + x, from.Y + dy + y))).ToList();
                    if (block.All(t => world.WhyNotPaved(t, PathWear.Gravel)?.StartsWith(NotWalked, StringComparison.Ordinal) == true))
                    {
                        return block;
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException($"No open {width} by {height} near {from}.");
    }

    /// <summary>Wear a lane in: trodden to packed, and the season's turn handing it to the routes.</summary>
    private static void WearIn(SimWorld world, IEnumerable<GridPos> lane, int wear = 120)
    {
        foreach (GridPos tile in lane)
        {
            world.Paths.Tread(tile, wear);
        }

        world.Paths.Decay(0);
    }

    /// <summary>A worn lane and a quarry standing — gravel may be staked along it.</summary>
    private static List<GridPos> AWornLaneWithAQuarry(SimWorld world, int length)
    {
        List<GridPos> lane = ALane(world, length);
        WearIn(world, lane);
        QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        Assert.True(world.GravelKnown);
        return lane;
    }

    private static List<Workplace> PavingSites(SimWorld world) =>
        world.Workplaces.Where(w => w.Construction is { PavesTiles: not null }).OrderBy(w => w.Id).ToList();

    private static void Stake(SimWorld world, IEnumerable<GridPos> tiles, BuildingKind road)
    {
        foreach (GridPos tile in tiles)
        {
            PlacementVerdict staked = world.PaintPaving(tile, road);
            Assert.True(staked.Allowed, $"{tile}: {staked.Reason}");
        }
    }

    /// <summary>
    /// A builder who mastered the trade here, and the village told — since D1210 cobble waits on the technique a home-grown
    /// master works out (`paving.md §11.2`), settled by <see cref="KnowledgeSystem"/> as every technique is.
    /// </summary>
    private static Villager MakeAMasterBuilder(SimWorld world)
    {
        int building = world.Config.Skills.Single(s => s.GrownBy == JobKind.Builder).Id;
        Villager master = world.Villagers.First(v => v.Alive && v.CanWork);
        SkillProgress progress = master.ProgressIn(building);
        progress.Work = int.MaxValue / 2;
        progress.Mastered = true;
        progress.MasteredHere = true;
        new KnowledgeSystem().Execute(world);
        return master;
    }

    // ---------------------------------------------------------------
    //  The unlocks (Joe's, A336)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Gravel waits on a quarry standing (Joe, A336: <i>"gravel unlocked once a quarry exists"</i>) — refused in words before,
    /// staked after.
    /// </summary>
    [Fact]
    public void GravelWaitsOnAQuarry()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = ALane(world, 3);
        WearIn(world, lane);

        Assert.False(world.GravelKnown);
        PlacementVerdict early = world.PaintPaving(lane[0], BuildingKind.GravelRoad);
        _output.WriteLine(early.Reason);
        Assert.False(early.Allowed, "Gravel was staked before any quarry stood.");
        Assert.Contains("quarry", early.Reason, StringComparison.Ordinal);
        Assert.False(world.IsUnlocked(BuildingKind.GravelRoad));

        QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        Assert.True(world.IsUnlocked(BuildingKind.GravelRoad));
        Assert.True(world.PaintPaving(lane[0], BuildingKind.GravelRoad).Allowed);
        Assert.Equal(PathWear.Gravel, world.Paths.StakedAt(lane[0]));
    }

    /// <summary>
    /// ⭐ Cobble waits on a living master builder (Joe, A336: <i>"cobble once the village has a master builder"</i>) — the skill
    /// in a person (§2.7), so it goes when they do. Since D1210 through the technique they work out, <i>setting cobbles</i>,
    /// which nobody here writes down in this test (`LoreRoadsTests` has the library that keeps it).
    /// </summary>
    [Fact]
    public void CobbleWaitsOnALivingMasterBuilder()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = ALane(world, 2);
        WearIn(world, lane);

        PlacementVerdict early = world.PaintPaving(lane[0], BuildingKind.CobbledRoad);
        _output.WriteLine(early.Reason);
        Assert.False(early.Allowed, "Cobble was staked with no master builder.");
        Assert.Contains("master builder", early.Reason, StringComparison.Ordinal);

        Villager master = MakeAMasterBuilder(world);
        Assert.True(world.PaintPaving(lane[0], BuildingKind.CobbledRoad).Allowed);

        master.Alive = false;
        new KnowledgeSystem().Execute(world);
        Assert.False(world.PaintPaving(lane[1], BuildingKind.CobbledRoad).Allowed, "A dead master's knowledge staked cobble.");
        Assert.Equal(PathWear.Cobble, world.Paths.StakedAt(lane[0]));
    }

    // ---------------------------------------------------------------
    //  The brush's ground (assumed overnight, §6 A4)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The player paves what the village proved matters (§2.6's thesis): never unworn grass, never water, never a field —
    /// each refused in words; a worn tile is enough, packed is not required.
    /// </summary>
    [Fact]
    public void OnlyAWornPathIsStaked()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = ALane(world, 3);
        QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));

        PlacementVerdict grass = world.PaintPaving(lane[0], BuildingKind.GravelRoad);
        _output.WriteLine(grass.Reason);
        Assert.False(grass.Allowed, "Unworn grass was staked.");
        Assert.Contains("worn path", grass.Reason, StringComparison.Ordinal);

        WearIn(world, lane.Take(1), wear: world.Config.PathWornAt);
        Assert.Equal(1, world.Paths.ClassAt(lane[0]));
        Assert.True(world.PaintPaving(lane[0], BuildingKind.GravelRoad).Allowed, "A worn (not packed) path was refused.");

        GridPos water = Enumerable.Range(0, world.Map.Tiles.Count).Select(world.Zones.PositionOf)
            .First(t => world.Map.TerrainAt(t) == Terrain.Water);
        world.Paths.Tread(water, 120);
        world.Paths.Decay(0);
        PlacementVerdict wet = world.PaintPaving(water, BuildingKind.GravelRoad);
        _output.WriteLine(wet.Reason);
        Assert.False(wet.Allowed, "Water was staked.");
    }

    /// <summary>
    /// ⭐ A gravel road takes cobble over it (the upgrade); a cobbled road refuses gravel; a laid road needs no wear to be
    /// paved again.
    /// </summary>
    [Fact]
    public void CobbleGoesOverGravelAndNeverTheOtherWay()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 2);
        world.Paths.Pave(lane[0], PathWear.Gravel);
        world.Paths.Pave(lane[1], PathWear.Cobble);
        MakeAMasterBuilder(world);
        world.Tick++;

        Assert.False(world.PaintPaving(lane[0], BuildingKind.GravelRoad).Allowed, "Gravel was staked over gravel.");
        Assert.False(world.PaintPaving(lane[1], BuildingKind.GravelRoad).Allowed, "Gravel was staked over cobble.");
        Assert.True(world.PaintPaving(lane[0], BuildingKind.CobbledRoad).Allowed, "Cobble was refused over gravel.");
    }

    // ---------------------------------------------------------------
    //  Stretches (assumed overnight, §6 A5)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A day's turn gathers the stakes into stretches of at most <c>paving_tiles_per_site</c>, each one builders' site priced
    /// per tile and standing among its tiles; the stakes are claimed, so a second gathering raises nothing new.
    /// </summary>
    [Fact]
    public void StakesAreGatheredIntoStretchesPricedPerTile()
    {
        SimWorld world = ALoop().World;
        int per = world.Config.PavingTilesPerSite;
        List<GridPos> lane = AWornLaneWithAQuarry(world, per + 2);
        Stake(world, lane, BuildingKind.GravelRoad);
        Assert.Equal(per + 2, world.Paths.UnclaimedStakes);
        Assert.Empty(PavingSites(world));

        world.TendThePaving();

        List<Workplace> sites = PavingSites(world);
        Assert.Equal(2, sites.Count);
        Assert.Equal(new[] { per, 2 }, sites.Select(s => s.Construction!.PavesTiles!.Count).OrderByDescending(n => n));
        Assert.Equal(0, world.Paths.UnclaimedStakes);
        Assert.All(lane, t => Assert.True(world.Paths.StakeIsClaimed(t), $"{t} was left unclaimed."));
        foreach (Workplace site in sites)
        {
            int tiles = site.Construction!.PavesTiles!.Count;
            Assert.Equal(BuildingKind.GravelRoad, site.Construction.Kind);
            Assert.Equal(world.Config.GravelRoadStonePerTile * tiles, site.Construction.Recipe.Materials.Single(m => m.Goods == Goods.Stone).Amount);
            Assert.Equal(world.Config.GravelRoadWorkTicksPerTile * tiles, site.Construction.Recipe.WorkTicks);
            Assert.Contains(site.Tile, site.Construction.PavesTiles!);
            _output.WriteLine($"{site.Name}: {tiles} tiles at {site.Tile}, {site.Construction.Recipe.Describe(world.GoodsCatalog)}");
        }

        world.TendThePaving();
        Assert.Equal(2, PavingSites(world).Count);
    }

    /// <summary>
    /// ⭐ A broad patch staked — a yard of worn ground, not a lane — is still cut into stretches no bigger than the cap, however
    /// many neighbours one tile has.
    /// </summary>
    [Fact]
    public void ABroadPatchIsCutIntoStretchesNoBiggerThanTheCap()
    {
        SimWorld world = ALoop().World;
        int per = world.Config.PavingTilesPerSite;
        List<GridPos> block = ABlock(world, 5, 5);
        WearIn(world, block);
        QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        Stake(world, block, BuildingKind.GravelRoad);

        world.TendThePaving();

        List<Workplace> sites = PavingSites(world);
        _output.WriteLine(string.Join(", ", sites.Select(s => s.Construction!.PavesTiles!.Count)));
        Assert.All(sites, s => Assert.InRange(s.Construction!.PavesTiles!.Count, 1, per));
        Assert.Equal(block.Count, sites.Sum(s => s.Construction!.PavesTiles!.Count));
        Assert.Equal(block.Count, sites.SelectMany(s => s.Construction!.PavesTiles!).Distinct().Count());
    }

    /// <summary>
    /// ⭐ The day's gathering is the sim's own, not the test's: a day stepped turns stakes into a site.
    /// </summary>
    [Fact]
    public void ADayGathersTheStakes()
    {
        SimLoop loop = ALoop();
        SimWorld world = loop.World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 3);
        Stake(world, lane, BuildingKind.GravelRoad);

        loop.Step(world.Config.TicksPerDay);

        Assert.Single(PavingSites(world));
        Assert.Equal(0, world.Paths.UnclaimedStakes);
    }

    /// <summary>⭐ A stretch is no shape on the ground: nothing marked there is refused for it, and it has no door.</summary>
    [Fact]
    public void AStretchIsNoObstacle()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 3);
        int standing = world.StandingGeneration;
        Stake(world, lane, BuildingKind.GravelRoad);
        world.TendThePaving();
        Workplace site = PavingSites(world).Single();

        Assert.Equal(standing, world.StandingGeneration);
        Assert.All(lane, t => Assert.False(world.SomethingStandsAt(t), $"The stretch stands at {t}."));
        Assert.All(lane, t => Assert.NotEqual(TravelCostField.Unreachable, world.TravelCost.CostToEnter(t)));
        Assert.Null(world.DoorOf(site));
    }

    // ---------------------------------------------------------------
    //  Laying
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Each tile turns to stone as its share of the work is done (A337: a builders' site lays it); finished, the whole
    /// stretch is the road, the site is gone and the routes price it today — not at the season's turn.
    /// </summary>
    [Fact]
    public void AStretchIsLaidTileByTileAndOpensWhenDone()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 4);
        Stake(world, lane, BuildingKind.GravelRoad);
        world.TendThePaving();
        Workplace site = PavingSites(world).Single();
        IReadOnlyList<GridPos> tiles = site.Construction!.PavesTiles!;
        BuildFixtures.StockTheSite(site);
        int packed = world.TravelCost.CostToEnter(lane[0]);
        int walkedPacked = world.TravelCost.Cost(lane[0], lane[^1]);

        for (int i = 0; i < world.Config.GravelRoadWorkTicksPerTile * 2; i++)
        {
            site.Construction.Work();
        }

        world.LayWhatIsWorked(site);
        Assert.Equal(walkedPacked, world.TravelCost.Cost(lane[0], lane[^1]));
        Assert.Equal(2, tiles.Count(t => world.Paths.PavedAt(t) == PathWear.Gravel));
        Assert.Equal(PathWear.Gravel, world.Paths.PavedAt(tiles[0]));
        Assert.Equal(PathWear.Gravel, world.Paths.PavedAt(tiles[1]));
        Assert.Equal(0, world.Paths.PavedAt(tiles[3]));

        for (int i = 0; i <= site.Construction.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        Assert.Empty(PavingSites(world));
        Assert.DoesNotContain(world.Workplaces, w => w.Id == site.Id);
        Assert.All(lane, t => Assert.Equal(PathWear.Gravel, world.Paths.PavedAt(t)));
        Assert.All(lane, t => Assert.Equal(0, world.Paths.StakedAt(t)));
        Assert.All(lane, t => Assert.Equal(world.Config.PathGravelTileCost, world.TravelCost.CostToEnter(t)));
        int walkedGravel = world.TravelCost.Cost(lane[0], lane[^1]);
        _output.WriteLine($"packed {packed} -> gravel {world.TravelCost.CostToEnter(lane[0])}; the walk {walkedPacked} -> {walkedGravel}");
        Assert.True(world.TravelCost.CostToEnter(lane[0]) < packed);
        Assert.True(walkedGravel < walkedPacked, "The routes were not told the road was open when it was finished.");
    }

    /// <summary>
    /// ⭐ A laid road never fades (§2.6): seasons of nobody walking take its wear down beneath it and leave the stone, and its
    /// price, where they were.
    /// </summary>
    [Fact]
    public void ALaidRoadNeverFades()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 2);
        world.Paths.Pave(lane[0], PathWear.Cobble);
        world.Paths.HandPavingToTheRoutes();

        for (int season = 0; season < 80; season++)
        {
            world.Paths.Decay(world.Config.PathWearDecayPerSeason);
        }

        Assert.Equal(0, world.Paths.At(lane[0]));
        Assert.Equal(0, world.Paths.ClassAt(lane[1]));
        Assert.Equal(PathWear.Cobble, world.Paths.PavedAt(lane[0]));
        Assert.Equal(world.Config.PathCobbleTileCost, world.TravelCost.CostToEnter(lane[0]));
        Assert.Equal(TravelCostField.BaseTileCost, world.TravelCost.CostToEnter(lane[1]));
    }

    /// <summary>
    /// ⭐⭐ The whole point, in ticks: a walk down a road is quicker than the same walk down the packed path it was, and a
    /// cobbled one quicker again.
    /// </summary>
    [Fact]
    public void AWalkDownARoadIsQuicker()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 10);
        GridPos a = lane[0], b = lane[^1];
        int packed = world.TravelCost.TicksBetween(a, b);
        int packedCost = world.TravelCost.Cost(a, b);

        foreach (GridPos t in lane)
        {
            world.Paths.Pave(t, PathWear.Gravel);
        }

        world.Paths.HandPavingToTheRoutes();
        int gravelCost = world.TravelCost.Cost(a, b);

        foreach (GridPos t in lane)
        {
            world.Paths.Pave(t, PathWear.Cobble);
        }

        world.Paths.HandPavingToTheRoutes();
        int cobbleCost = world.TravelCost.Cost(a, b);
        _output.WriteLine($"ten tiles: packed {packedCost} ({packed} ticks), gravel {gravelCost}, cobble {cobbleCost} "
            + $"({world.TravelCost.TicksBetween(a, b)} ticks)");
        Assert.True(gravelCost < packedCost, "Gravel was no quicker than packed earth.");
        Assert.True(cobbleCost < gravelCost, "Cobble was no quicker than gravel.");
    }

    // ---------------------------------------------------------------
    //  Calling it off, taking it up (assumed overnight, §6 A7–A8)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ Erasing a claimed stake calls its whole stretch off: the laid tiles stay, the unlaid come up, and what was delivered
    /// for the unlaid share goes back to store.
    /// </summary>
    [Fact]
    public void CallingAStretchOffKeepsWhatIsLaidAndHandsBackTheRest()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 4);
        Stake(world, lane, BuildingKind.GravelRoad);
        world.TendThePaving();
        Workplace site = PavingSites(world).Single();
        IReadOnlyList<GridPos> tiles = site.Construction!.PavesTiles!;
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i < world.Config.GravelRoadWorkTicksPerTile; i++)
        {
            site.Construction.Work();
        }

        world.LayWhatIsWorked(site);
        int before = world.InStores(Goods.Stone);

        world.ErasePaving(tiles[2]);

        Assert.Empty(PavingSites(world));
        Assert.Equal(PathWear.Gravel, world.Paths.PavedAt(tiles[0]));
        Assert.All(tiles.Skip(1), t => Assert.Equal(0, world.Paths.PavedAt(t)));
        Assert.All(tiles, t => Assert.Equal(0, world.Paths.StakedAt(t)));
        Assert.Equal(0, world.Paths.StakedTiles);
        int back = world.InStores(Goods.Stone) - before;
        _output.WriteLine($"called off with 1 of 4 laid: {back} stone back of {world.Config.GravelRoadStonePerTile * 4}");
        Assert.Equal(world.Config.GravelRoadStonePerTile * 3, back);
    }

    /// <summary>A stake no site has taken simply comes up.</summary>
    [Fact]
    public void AnUnclaimedStakeComesUp()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 2);
        Stake(world, lane, BuildingKind.GravelRoad);

        world.ErasePaving(lane[0]);

        Assert.Equal(0, world.Paths.StakedAt(lane[0]));
        Assert.Equal(1, world.Paths.UnclaimedStakes);
    }

    /// <summary>
    /// ⭐ <i>Take up road</i> (S7): the stone comes up at once, <c>demolition_returns_percent</c> of it to store, and the tile is
    /// the path its wear says.
    /// </summary>
    [Fact]
    public void TakingARoadUpReturnsItsShare()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 3);
        world.Paths.Pave(lane[1], PathWear.Cobble);
        world.Paths.HandPavingToTheRoutes();
        int cobbled = world.TravelCost.Cost(lane[0], lane[2]);
        lane = new List<GridPos> { lane[1] };
        int before = world.InStores(Goods.Stone);

        Assert.True(world.LiftPaving(lane[0]).Allowed);
        Assert.True(world.TravelCost.Cost(new GridPos(lane[0].X - 1, lane[0].Y), new GridPos(lane[0].X + 1, lane[0].Y)) > cobbled,
            "The routes still walk the road that was taken up.");

        Assert.Equal(0, world.Paths.PavedAt(lane[0]));
        Assert.Equal(world.Config.CobbledRoadStonePerTile * world.Config.DemolitionReturnsPercent / 100, world.InStores(Goods.Stone) - before);
        Assert.Equal(world.Config.PathPackedTileCost, world.TravelCost.CostToEnter(lane[0]));
        Assert.False(world.LiftPaving(lane[0]).Allowed, "Took up a road that was not there.");
    }

    /// <summary>⭐ Nothing is marked over a road or its stakes (S8) — the stone comes up first, in words.</summary>
    [Fact]
    public void NothingIsBuiltOverARoad()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 8);
        lane = lane.Where(t => world.CanBuildAt(BuildingKind.Well, t).Allowed).Take(1).ToList();
        Assert.True(lane.Count == 1, "Every tile of the pose's lane would refuse a well anyway.");

        world.Paths.Stake(lane[0], PathWear.Gravel);
        PlacementVerdict staked = world.CanBuildAt(BuildingKind.Well, lane[0]);
        _output.WriteLine(staked.Reason);
        Assert.False(staked.Allowed, "A well was marked over a stake.");
        Assert.Contains("road", staked.Reason, StringComparison.Ordinal);

        world.Paths.Pave(lane[0], PathWear.Gravel);
        PlacementVerdict laid = world.CanBuildAt(BuildingKind.Well, lane[0]);
        _output.WriteLine(laid.Reason);
        Assert.False(laid.Allowed, "A well was marked over a road.");
        Assert.Contains("road", laid.Reason, StringComparison.Ordinal);
    }

    /// <summary>A road is not a building the player places by its card — it is staked with the brush.</summary>
    [Fact]
    public void ARoadIsNotMarkedLikeABuilding()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 1);
        PlacementVerdict marked = world.CanBuildAt(BuildingKind.GravelRoad, lane[0]);
        _output.WriteLine(marked.Reason);
        Assert.False(marked.Allowed);
        Assert.Contains("brush", marked.Reason, StringComparison.Ordinal);
    }

    /// <summary>⭐ A road never grows back, nor ground staked for one (§2.6's fossil) — where a wood could otherwise creep in.</summary>
    [Fact]
    public void NoWoodCreepsOntoARoad()
    {
        SimWorld world = ALoop().World;
        GridPos felled = Enumerable.Range(0, world.Map.Tiles.Count).Select(world.Zones.PositionOf)
            .Where(t => world.Map.TerrainAt(t) == Terrain.Forest && !world.Zones.IsResidential(t) && !world.IsFarmGround(t))
            .First(t => Enumerable.Range(-1, 3).Any(d => world.Map.Contains(new GridPos(t.X + d, t.Y + 1))
                && world.Map.TerrainAt(new GridPos(t.X + d, t.Y + 1)) == Terrain.Forest));
        world.Harvest(felled);
        Assert.Equal(Terrain.Grass, world.Map.TerrainAt(felled));
        Assert.True(Systems.RegrowthSystem.CanGrowHere(world, felled), "The pose's clearing could not grow back anyway.");

        world.Paths.Stake(felled, PathWear.Gravel);
        Assert.False(Systems.RegrowthSystem.CanGrowHere(world, felled), "A wood may creep onto a staked road.");
        world.Paths.Pave(felled, PathWear.Gravel);
        Assert.False(Systems.RegrowthSystem.CanGrowHere(world, felled), "A wood may creep onto a road.");
    }

    // ---------------------------------------------------------------
    //  Order (assumed overnight, §6 A6)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A stretch trails every building in the queue — the village improving its streets waits on what it needs — unless the
    /// player moves it up.
    /// </summary>
    [Fact]
    public void AStretchTrailsTheQueueUntilMovedUp()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 2);
        Stake(world, lane, BuildingKind.GravelRoad);
        world.TendThePaving();
        Workplace road = PavingSites(world).Single();

        GridPos wellAt = Enumerable.Range(0, world.Map.Tiles.Count).Select(world.Zones.PositionOf)
            .Where(t => world.CanBuildAt(BuildingKind.Well, t).Allowed)
            .OrderBy(t => Math.Abs(t.X - lane[0].X) + Math.Abs(t.Y - lane[0].Y)).First();
        Assert.True(world.Mark(BuildingKind.Well, wellAt).Allowed);
        Workplace well = world.BuildQueue().Single(w => w.Construction!.Kind == BuildingKind.Well);
        Assert.True(well.Id > road.Id, "The well was marked after the road and should have the larger id.");

        List<Workplace> queue = world.BuildQueue();
        Assert.True(queue.IndexOf(well) < queue.IndexOf(road), "The road went ahead of a building marked after it.");

        Assert.True(world.MoveInBuildQueue(road, -1));
        queue = world.BuildQueue();
        Assert.True(queue.IndexOf(road) < queue.IndexOf(well), "Moving the road up did not move it.");
    }

    // ---------------------------------------------------------------
    //  The builders do it (end to end)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ Played, not posed: in the shipped established village with a builder kept at the hut, a staked stretch is gathered,
    /// its stone hauled and every tile laid inside a season — the brush, the day's turn, the builders and the routes all real.
    /// </summary>
    [Fact]
    public void TheBuildersLayAStakedStretch()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.EstablishedWithNoFever(), sink);
        SimWorld world = loop.World;
        world.SetPinnedTrade(world.Villagers.First(v => v.Alive && v.CanWork), JobKind.Builder);
        List<GridPos> lane = AWornLaneWithAQuarry(world, 5);
        world.StoreBuildings.First(s => s.HasRoomFor(Goods.Stone)).Put(Goods.Stone, 40);
        Stake(world, lane, BuildingKind.GravelRoad);

        int ticks = 0;
        bool sawItHalfLaid = false;
        for (; ticks < world.Config.TicksPerSeason && lane.Any(t => world.Paths.PavedAt(t) == 0); ticks++)
        {
            loop.StepOnce();
            sawItHalfLaid |= PavingSites(world).Count > 0 && lane.Any(t => world.Paths.PavedAt(t) != 0);
        }

        Assert.True(sawItHalfLaid, "The stretch went from staked to laid in one step — the builders' work never laid a tile.");

        _output.WriteLine($"laid in {ticks} ticks ({ticks / world.Config.TicksPerDay} days)");
        Assert.All(lane, t => Assert.Equal(PathWear.Gravel, world.Paths.PavedAt(t)));
        Assert.Empty(PavingSites(world));
        Assert.Contains(sink.Entries, line => line.Message.Contains("gravel road is laid", StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------
    //  Determinism and saves
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A road and a stake are in the fingerprint — which tile, and which stone — and a village with neither hashes as it did
    /// before W9 (sparse: no golden moves).
    /// </summary>
    [Fact]
    public void PavingIsInTheFingerprint()
    {
        SimWorld a = ALoop().World, b = ALoop().World;
        GridPos tile = ALane(a, 1)[0];
        ulong none = StateHash.Compute(a);
        Assert.Equal(none, StateHash.Compute(b));

        a.Paths.Pave(tile, PathWear.Gravel);
        b.Paths.Pave(tile, PathWear.Cobble);
        Assert.NotEqual(none, StateHash.Compute(a));
        Assert.NotEqual(StateHash.Compute(a), StateHash.Compute(b));

        SimWorld c = ALoop().World;
        c.Paths.Stake(tile, PathWear.Gravel);
        Assert.NotEqual(none, StateHash.Compute(c));
        Assert.NotEqual(StateHash.Compute(a), StateHash.Compute(c));

        a.Paths.Unpave(tile);
        Assert.Equal(none, StateHash.Compute(a));
    }

    /// <summary>
    /// ⭐ Saved and opened: the roads, the stakes, the claimed stretch half-laid, and the stretch's tiles all come back, and the
    /// village hashes the same.
    /// </summary>
    [Fact]
    public void PavingSurvivesASave()
    {
        SimLoop loop = ALoop();
        SimWorld world = loop.World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 5);
        Stake(world, lane.Take(4), BuildingKind.GravelRoad);
        world.TendThePaving();
        Stake(world, lane.Skip(4), BuildingKind.GravelRoad);
        Workplace site = PavingSites(world).Single();
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i < world.Config.GravelRoadWorkTicksPerTile * 2; i++)
        {
            site.Construction!.Work();
        }

        world.LayWhatIsWorked(site);

        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-02 03:00", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        SimWorld back = loaded.World;

        Assert.Equal(StateHash.Compute(world), StateHash.Compute(back));
        Assert.Equal(world.Paths.PavedTiles, back.Paths.PavedTiles);
        Assert.Equal(world.Paths.StakedTiles, back.Paths.StakedTiles);
        Assert.Equal(1, back.Paths.UnclaimedStakes);
        Workplace again = PavingSites(back).Single();
        Assert.Equal(site.Construction!.PavesTiles, again.Construction!.PavesTiles);
        Assert.All(lane, t => Assert.Equal(world.TravelCost.CostToEnter(t), back.TravelCost.CostToEnter(t)));
    }

    /// <summary>A save from before W9 has no paving keys and opens with no roads.</summary>
    [Fact]
    public void ASaveFromBeforePavingOpensWithNoRoads()
    {
        SimLoop loop = ALoop();
        JsonObject document = SaveGame.Capture(loop, "test", "2026-12-02 03:00", "test");
        string text = SaveFile.TextOf(document);
        Assert.DoesNotContain("\"paved\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"paves\"", text, StringComparison.Ordinal);

        SimLoop loaded = SaveGame.Load(JsonNode.Parse(text)!.AsObject(), loop.World.Config, null);
        Assert.Equal(0, loaded.World.Paths.PavedTiles);
        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(loaded.World));
    }

    // ---------------------------------------------------------------
    //  The data
    // ---------------------------------------------------------------

    /// <summary>The costs are validated: stone is never dearer than earth, cobble never dearer than gravel, none below one.</summary>
    [Fact]
    public void ThePavedCostsAreValidated()
    {
        SimConfig shipped = VillageFixtures.Village;
        Assert.Throws<SimConfigException>(() => (shipped with { PathGravelTileCost = shipped.PathPackedTileCost + 1 }).Validate());
        Assert.Throws<SimConfigException>(() => (shipped with { PathCobbleTileCost = shipped.PathGravelTileCost + 1 }).Validate());
        Assert.Throws<SimConfigException>(() => (shipped with { PathCobbleTileCost = 0 }).Validate());
        Assert.Throws<SimConfigException>(() => (shipped with { PavingTilesPerSite = 0 }).Validate());
    }

    /// <summary>
    /// ⭐ <i>What's here</i> names a road (D1162, Joe's Willowdale note 2: <i>"What's here ignores gravel"</i>): a laid tile says its
    /// road — never the packed trail its wear beneath still counts — and a stake says what it will be and whether the builders have
    /// it; bare worn ground says nothing here (its trail line is the view's, from the wear).
    /// </summary>
    [Fact]
    public void WhatsHereNamesTheRoad()
    {
        SimWorld world = ALoop().World;
        List<GridPos> lane = AWornLaneWithAQuarry(world, 4);
        string gravel = world.BuildingsCatalog.NameOf(BuildingKind.GravelRoad);
        string cobble = world.BuildingsCatalog.NameOf(BuildingKind.CobbledRoad);
        Assert.Null(world.SayTheRoad(lane[0]));

        world.Paths.Pave(lane[0], PathWear.Gravel);
        world.Paths.Pave(lane[1], PathWear.Cobble);
        world.Paths.Stake(lane[2], PathWear.Gravel);
        Assert.StartsWith($"A {gravel}", world.SayTheRoad(lane[0]), StringComparison.Ordinal);
        Assert.StartsWith($"A {cobble}", world.SayTheRoad(lane[1]), StringComparison.Ordinal);
        Assert.DoesNotContain("packed", world.SayTheRoad(lane[0]), StringComparison.Ordinal);
        Assert.Equal($"Staked out for a {gravel} — waiting for the builders.", world.SayTheRoad(lane[2]));

        world.Paths.Stake(lane[0], PathWear.Cobble);
        Assert.EndsWith($"Staked to be {cobble} over it — waiting for the builders.", world.SayTheRoad(lane[0]), StringComparison.Ordinal);
        Assert.Null(world.SayTheRoad(lane[3]));
    }
}

using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The word before pulling down an orchard or a farm — <c>specs/pull-down-word.md</c> (D1240; Joe: <i>"pulling down an orchard:
/// needs a warning - so do fields."</i>, his three calls as recommended). The sim says what the ground loses; null asks nothing.
/// </summary>
public sealed class PullDownWordTests
{
    private const int Wheat = 1;
    private const int Barley = 2;
    private const int Pears = 4;

    private readonly ITestOutputHelper _output;

    public PullDownWordTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static SimWorld World() => SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;

    /// <summary>The clock set to the start of <paramref name="year"/> — a tree's age is a year number.</summary>
    private static void SetTheYear(SimWorld world, int year) => world.Tick = (ulong)(world.Config.TicksPerYear * (year - 1));

    private static List<GridPos> GroundOf(SimWorld world, Workplace farm) =>
        world.Zones.WorkGroundOf(farm.Id).Select(world.Zones.PositionOf).Distinct().ToList();

    /// <summary>§1 call 1: an orchard's trees — the count, the fruit, the planting year, the first bearing and the row's wait.</summary>
    [Fact]
    public void AnOrchardsTreesAreCountedWithTheirYears()
    {
        SimWorld world = World();
        Workplace orchard = OrchardTests.RaiseAnOrchard(world);
        Assert.True(FarmFixtures.GiveItGround(world, orchard, reach: 2) > 0);
        List<GridPos> trees = OrchardTests.PlantEveryTile(world, orchard, plantedIn: 26);
        SetTheYear(world, 50);

        string? said = world.WhatPullingDownLoses(orchard.Tile);
        _output.WriteLine(said);
        Assert.Equal(
            $"Its {trees.Count} apple trees are grubbed up with it, planted in Year 26 and bearing since Year 46. "
                + "New trees take 20 years to bear.",
            said);
    }

    /// <summary>
    /// §2: two fruits are each named; the years run from the earliest planting to the latest; young trees bear "from"; the wait is
    /// the row's (`bears_after_years`, seven here), never typed.
    /// </summary>
    [Fact]
    public void TwoFruitsAreBothNamedAndYoungTreesBearFrom()
    {
        SimConfig sevenYears = Config with { Crops = Config.Crops.Select(c => c.IsTree ? c with { BearsAfterYears = 7 } : c).ToArray() };
        SimWorld world = SimFactory.CreatePhase0(sevenYears, new InMemoryLogSink()).World;
        Workplace orchard = OrchardTests.RaiseAnOrchard(world);
        Assert.True(FarmFixtures.GiveItGround(world, orchard, reach: 2) > 0);
        List<GridPos> trees = OrchardTests.PlantEveryTile(world, orchard, plantedIn: 40);
        GridPos pear = trees[^1];
        world.Map.SetCrop(pear, Pears);
        world.Map.SetPlantedYear(pear, 44);
        SetTheYear(world, 45);

        Assert.Equal(
            $"Its {trees.Count - 1} apple trees and 1 pear tree are grubbed up with it, planted from Year 40 to Year 44 and "
                + "bearing from Year 47. New trees take 7 years to bear.",
            world.WhatPullingDownLoses(orchard.Tile));
    }

    /// <summary>§1 call 1: a farm's standing crop, by crop, and its bare ploughed ground counted apart.</summary>
    [Fact]
    public void AFarmsStandingCropAndPloughedGroundAreCountedApart()
    {
        SimWorld world = World();
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        Assert.True(FarmFixtures.GiveItGround(world, farm, reach: 2) > 0);
        List<GridPos> field = GroundOf(world, farm).Where(t => world.Map.TerrainAt(t) == Terrain.Field).ToList();
        Assert.True(field.Count >= 6, $"Only {field.Count} ploughed tiles.");

        Assert.Equal($"Its field goes back to grass with it: {field.Count} ploughed tiles.", world.WhatPullingDownLoses(farm.Tile));

        for (int i = 0; i < 3; i++)
        {
            world.SetTerrain(field[i], i == 0 ? Terrain.Ripe : Terrain.Sown);
            world.Map.SetCrop(field[i], Wheat);
        }

        world.SetTerrain(field[3], Terrain.Sown);
        world.Map.SetCrop(field[3], Barley);

        Assert.Equal(
            $"Its field goes back to grass with it: 3 tiles of wheat and 1 of barley standing, not yet reaped, and {field.Count - 4} "
                + "more ploughed.",
            world.WhatPullingDownLoses(farm.Tile));
    }

    /// <summary>§1 call 2: a bare farm, a bare orchard and a building that is no farm say nothing — no question.</summary>
    [Fact]
    public void NothingToLoseAsksNothing()
    {
        SimWorld world = World();
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        Workplace orchard = OrchardTests.RaiseAnOrchard(world);
        Assert.True(FarmFixtures.GiveItGround(world, orchard, reach: 2) > 0);

        Assert.Null(world.WhatPullingDownLoses(farm.Tile));
        Assert.Null(world.WhatPullingDownLoses(orchard.Tile));
        Assert.Null(world.WhatPullingDownLoses(world.Map.FoundingSite));
    }

    /// <summary>§2: a farm already coming down, or kept for a technique first worked out there (D1179), is not asked about.</summary>
    [Fact]
    public void AFarmComingDownOrKeptAsksNothing()
    {
        SimWorld world = World();
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        Assert.True(FarmFixtures.GiveItGround(world, farm, reach: 2) > 0);
        Assert.NotNull(world.WhatPullingDownLoses(farm.Tile));

        Villager farmer = world.Villagers.First(v => v.Alive && v.WorkplaceId == 0);
        farmer.WorkplaceId = farm.Id;
        farm.WorkerIds.Add(farmer.Id);
        int technique = Enumerable.Range(0, world.KnowledgeStates.Length)
            .First(i => world.KnowledgeStates[i] == KnowledgeState.Unknown && world.FirstKnownOf(i) is null);
        world.KnowledgeStates[technique] = KnowledgeState.Known;
        world.LastKnowerIds[technique] = farmer.Id;
        world.KeepTheRecords();
        Assert.NotNull(world.WhyItIsKept(farm));
        Assert.Null(world.WhatPullingDownLoses(farm.Tile));

        SimWorld other = World();
        Workplace second = FarmFixtures.RaiseAFarm(other);
        Assert.True(FarmFixtures.GiveItGround(other, second, reach: 2) > 0);
        Assert.True(other.MarkDemolition(second.Tile).Allowed);
        Assert.NotNull(other.DemolitionSiteAt(second.Tile));
        Assert.Null(other.WhatPullingDownLoses(second.Tile));
    }
}

using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The way on and off a bridge is kept clear (D1312, `specs/bridges.md §4.2`) — Joe, of a house raised across the mouth of his
/// stone bridge: <i>"how can we prevent houses from being built in front of bridges like in the screenshot? (the bridge was there
/// first)"</i>.
/// </summary>
public sealed class BridgeApproachTests
{
    private readonly ITestOutputHelper _output;

    public BridgeApproachTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Open => ShippedConfig.Load() with
    {
        BridgeUnlockPopulation = 0,
        StoneBridgeUnlockCrossings = 0,
    };

    private static SimWorld AValley(SimConfig config)
    {
        SimWorld world = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;
        for (int i = 0; i < world.Zones.Residential.Count; i++)
        {
            if (world.Zones.Residential[i])
            {
                world.Zones.SetResidential(world.Zones.PositionOf(i), false);
            }
        }

        return world;
    }

    /// <summary>Every tile of the valley the rule keeps.</summary>
    private static List<GridPos> Kept(SimWorld world)
    {
        var kept = new List<GridPos>();
        for (int y = world.Map.MinY; y < world.Map.MinY + world.Map.Height; y++)
        {
            for (int x = world.Map.MinX; x < world.Map.MinX + world.Map.Width; x++)
            {
                if (world.OnABridgesApproach(new GridPos(x, y)))
                {
                    kept.Add(new GridPos(x, y));
                }
            }
        }

        return kept;
    }

    private static Household AFamily(SimWorld world)
    {
        var family = new Household
        {
            Stockpile = world.NewStockpile(),
            Id = 900 + world.Households.Count,
            Surname = "F" + world.Households.Count,
        };
        world.Households.Add(family);
        return family;
    }

    /// <summary>Paint the ground round the far end for houses and raise as many as it will take — every tile a house or yard took.</summary>
    private (HashSet<GridPos> Taken, int Houses) FillTheFarBank(SimWorld world, Bridge bridge, int families)
    {
        GridPos far = bridge.Far.ToTile();
        for (int dy = -5; dy <= 5; dy++)
        {
            for (int dx = -5; dx <= 5; dx++)
            {
                world.PaintResidential(new GridPos(far.X + dx, far.Y + dy));
            }
        }

        var taken = new HashSet<GridPos>();
        int houses = 0;
        for (int i = 0; i < families; i++)
        {
            Household family = AFamily(world);
            HomeSite site;
            try
            {
                site = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
            }
            catch (Household.NoRoomToBuildException)
            {
                break;
            }

            world.MarkHome(family.Id, site);
            houses++;
            taken.UnionWith(family.FencedTiles);
            taken.UnionWith(world.HomeFootprintAt(site.Front, site.Facing).CoveredTiles());
        }

        _output.WriteLine($"{houses} houses round {far}, on {string.Join(" ", taken.OrderBy(t => t.Y).ThenBy(t => t.X))}");
        return (taken, houses);
    }

    /// <summary>⭐⭐ However many families settle the far bank, none of their houses or yards stands in front of the bridge.</summary>
    /// <remarks>The premise is the same bank with the dial at nothing: there, somebody does (Joe's Elderwood).</remarks>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void NoHouseOrYardIsChosenInFrontOfABridge(int slant)
    {
        SimWorld before = AValley(Open with { BridgeApproachTiles = 0 });
        Bridge was = BridgeTests.RaiseABridge(before, BridgeTests.ACrossing(before, slant));
        (HashSet<GridPos> takenBefore, _) = FillTheFarBank(before, was, 12);

        SimWorld world = AValley(Open);
        Bridge bridge = BridgeTests.RaiseABridge(world, BridgeTests.ACrossing(world, slant));
        Assert.Equal(was.Far, bridge.Far);
        List<GridPos> kept = Kept(world);
        Assert.True(takenBefore.Overlaps(kept), "Nobody built in front of the bridge without the rule, so this proves nothing.");

        (HashSet<GridPos> taken, int houses) = FillTheFarBank(world, bridge, 12);
        Assert.True(houses >= 2, $"only {houses} houses were raised");
        Assert.DoesNotContain(kept, taken.Contains);
        Assert.Null(world.WhatShuts(bridge));
    }

    /// <summary>A yard that reaches into the way on is fenced short of it, and the chooser counts the tiles it loses.</summary>
    [Fact]
    public void AYardStopsShortOfTheWayOnAndIsCountedShort()
    {
        SimWorld world = AValley(Open);
        Bridge bridge = BridgeTests.RaiseABridge(world, BridgeTests.ACrossing(world));
        GridPos far = bridge.Far.ToTile();
        for (int dy = -6; dy <= 6; dy++)
        {
            for (int dx = -6; dx <= 6; dx++)
            {
                world.PaintResidential(new GridPos(far.X + dx, far.Y + dy));
            }
        }

        Household family = AFamily(world);
        int short_ = 0;
        foreach (GridPos front in world.Zones.WholeResidentialTiles)
        {
            foreach (Angle facing in PlotShape.Quarters)
            {
                PlotShape plot = world.PlotFor(front, facing, family.Id);
                int lost = Household.TilesClippedOff(world, plot);
                if (lost < 0 || !plot.Tiles.Any(world.OnABridgesApproach))
                {
                    continue;
                }

                short_++;
                List<GridPos> fenced = world.FencedTilesFor(plot);
                Assert.DoesNotContain(fenced, world.OnABridgesApproach);
                Assert.Equal(plot.Tiles.Count - fenced.Count, lost - plot.Unreached);
            }
        }

        Assert.True(short_ > 0, "No plot's yard reached the way on, so this proves nothing.");
    }

    /// <summary>The ground kept is three tiles wide and two deep beyond each end, the end's own row with it, and dry.</summary>
    [Fact]
    public void TheGroundKeptIsThreeWideAndTwoDeep()
    {
        SimWorld world = AValley(Open);
        BridgeTests.Crossing crossing = BridgeTests.ACrossing(world);
        Assert.Empty(Kept(world));
        Bridge bridge = BridgeTests.RaiseABridge(world, crossing);

        var expected = new List<GridPos>();
        GridPos north = crossing.From.ToTile(), south = crossing.To.ToTile();
        Assert.Equal(north.X, south.X);
        Assert.True(north.Y < south.Y);
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int out_ = 0; out_ <= 2; out_++)
            {
                expected.Add(new GridPos(north.X + dx, north.Y - out_));
                expected.Add(new GridPos(south.X + dx, south.Y + out_));
            }
        }

        expected.RemoveAll(t => world.Map.TerrainAt(t) == Terrain.Water);
        Assert.Equal(expected.OrderBy(t => t.Y).ThenBy(t => t.X), Kept(world));

        // A dial: one deeper keeps a row more at each end, and pulling the bridge down gives the ground back.
        SimWorld deeper = AValley(Open with { BridgeApproachTiles = 3 });
        BridgeTests.RaiseABridge(deeper, crossing);
        Assert.True(Kept(deeper).Count > expected.Count);
        Assert.True(world.Demolish(bridge).Allowed);
        Assert.Empty(Kept(world));
    }

    /// <summary>The player may not build there either and is told why, by the bridge's name; the ground is open otherwise.</summary>
    [Fact]
    public void ThePlayersOwnPlacingKeepsOffItAndSaysWhy()
    {
        SimWorld world = AValley(Open);
        BridgeTests.Crossing crossing = BridgeTests.ACrossing(world);
        Assert.True(world.MarkBridge(BuildingKind.Bridge, crossing.From, crossing.To).Allowed);
        Workplace site = world.Workplaces.Single(w => w.Construction is { BridgeTo: not null });
        GridPos ahead = Kept(world).First(t => !world.BridgeLandsOn(t) && world.TravelCost.CanReach(world.Map.FoundingSite, t)
            && !world.SomethingStandsAt(t));

        Assert.Equal("That is the way onto the bridge marked out there — it would stand in front of it.",
            world.CanBuildAt(BuildingKind.Well, ahead).Reason);

        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        string name = world.Bridges.Single().Name;
        Assert.Equal($"That is the way onto {name} — it would stand in front of it.", world.CanBuildAt(BuildingKind.Well, ahead).Reason);

        // Walked and painted as it was.
        Assert.False(world.SomethingStandsAt(ahead));
        Assert.True(world.IsWalkable(ahead));
        Assert.True(world.PaintResidential(ahead).Allowed);
    }

    /// <summary>
    /// ⭐ A bridge something already stands across says so and names it — Joe's bridge 1, as his save has it — and a new one is not
    /// laid against a wall. One open side is a way off, and then nothing is said.
    /// </summary>
    [Fact]
    public void AnEndSomethingStandsAcrossIsSaidAndNoBridgeIsDraggedToOne()
    {
        SimWorld world = AValley(Open with { BridgeApproachTiles = 0 });
        BridgeTests.Crossing crossing = BridgeTests.ACrossing(world);
        Bridge bridge = BridgeTests.RaiseABridge(world, crossing);
        GridPos far = bridge.Far.ToTile();
        Assert.Null(world.WhatShuts(bridge));

        var ways = new[] { (0, -1), (1, 0), (0, 1), (-1, 0) }
            .Select(d => new GridPos(far.X + d.Item1, far.Y + d.Item2))
            .Where(t => !bridge.Holds(t) && world.IsWalkable(t)).ToList();
        Assert.NotEmpty(ways);
        for (int i = 0; i < ways.Count; i++)
        {
            Assert.Null(world.WhatShuts(bridge));
            world.Wells.Add(new Well { Position = Point.CentreOf(ways[i]), Name = $"well {i + 1}", Kind = BuildingKind.Well });
            world.StandingChanged();
        }

        Assert.Matches("^Nobody can step off its end — well [1-4] is in the way\\.$", world.WhatShuts(bridge));

        string said = world.WhatShuts(bridge)!;
        world.Bridges.Remove(bridge);
        world.StandingChanged();
        Assert.Equal(said, world.BridgeLineFrom(BuildingKind.Bridge, crossing.From, crossing.To).Reason);
        world.Wells.RemoveAt(0);
        world.StandingChanged();
        Assert.True(world.BridgeLineFrom(BuildingKind.Bridge, crossing.From, crossing.To).Allowed);
    }

    /// <summary>A pasture is not fenced across the way onto a bridge.</summary>
    [Fact]
    public void NoPastureIsFencedAcrossTheWayOntoABridge()
    {
        SimWorld world = AValley(Open);
        Bridge bridge = BridgeTests.RaiseABridge(world, BridgeTests.ACrossing(world));
        Workplace barn = HerdTests.RaiseABarn(world);
        List<GridPos> way = Kept(world).Where(t => !world.BridgeLandsOn(t)
            && t.ManhattanDistanceTo(bridge.Near.ToTile()) < t.ManhattanDistanceTo(bridge.Far.ToTile())).ToList();
        Assert.NotEmpty(way);
        foreach (GridPos tile in way)
        {
            world.Zones.SetWorkGround(tile, barn.Id);
        }

        Assert.Equal($"It would fence in the way onto {bridge.Name} — take the pasture off that ground first.", world.WhyNotFence(barn));
    }

    /// <summary>A dial out of range is refused at the load, by name.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public void TheDialIsChecked(int tiles)
    {
        SimConfigException refused = Assert.Throws<SimConfigException>(() => (Open with { BridgeApproachTiles = tiles }).Validate());
        Assert.Contains("bridge_approach_tiles", refused.Message, StringComparison.Ordinal);
    }
}

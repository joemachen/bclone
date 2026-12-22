using Kith.Sim.Core;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Homes off another building's ground (D1355; Joe's Larkspur, 2026-12-21, then *"All as recommended"*): the Mason house's yard
/// stood two tiles inside barn 1's fence, the Meadows yard on the forester's ground, and home paint lay on eight of the forester's
/// tiles — the village picked its house sites without looking at either. The brush skips a building's work ground and the inside of
/// a fence; a new house's plot never has a tile inside a fence, never stands on work ground, and its yard goes round it. Houses
/// already standing are left alone (Joe: "Leave them", D1358).
/// </summary>
public sealed class HomesOffWorkGroundTests
{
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

    /// <summary>A barn with a compact pasture, fenced and the fence finished.</summary>
    private static (SimWorld World, Workplace Barn) AFencedPasture()
    {
        (SimWorld world, Workplace barn) = PastureFenceTests.ABarnWithPasture();
        Assert.True(world.FenceThePasture(barn).Allowed);
        PastureFenceTests.FinishTheFence(world, barn);
        Assert.NotEmpty(barn.FencedTiles);
        return (world, barn);
    }

    private static List<GridPos> PastureOf(SimWorld world, Workplace barn) =>
        world.Zones.WorkGroundOf(barn.Id).Select(world.Zones.PositionOf).ToList();

    /// <summary>
    /// A village founded with its buildings keeps the brush's rule: its forester was given the nearest wood, inside the diamond then
    /// painted for the founders' homes, and a house may not stand on work ground — so the founders' houses stood at the village's edge.
    /// The hut fells outside that diamond now, and no home is painted on any building's ground. Seeds 1–12, as the tavern's guard walks them.
    /// </summary>
    [Fact]
    public void TheFoundersHomeGroundIsNobodysWorkGround()
    {
        int woodInTheDiamond = 0;
        foreach (ulong seed in Enumerable.Range(1, 12).Select(s => (ulong)s))
        {
            SimWorld world = SimFactory.CreatePhase0(VillageFixtures.Village, new Logging.InMemoryLogSink(), seed).World;
            GridPos cart = world.Map.FoundingSite;
            int radius = world.Config.StartingResidentialRadius;
            Workplace forester = world.Workplaces.Single(w => w.Kind == JobKind.Forester);
            List<GridPos> wood = world.Zones.WorkGroundOf(forester.Id).Select(world.Zones.PositionOf).ToList();
            Assert.True(wood.Count >= forester.Capacity * world.Config.WorkGroundTilesPerWorker, $"seed {seed}: the forester was given {wood.Count} tiles");
            Assert.DoesNotContain(wood, t => t.ManhattanDistanceTo(cart) <= radius);
            Assert.DoesNotContain(world.Zones.WholeResidentialTiles, world.AnotherBuildingsGround);

            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var t = new GridPos(cart.X + dx, cart.Y + dy);
                    woodInTheDiamond += Math.Abs(dx) + Math.Abs(dy) <= radius && world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Forest
                        && world.TravelCost.CanReach(t, cart) ? 1 : 0;
                }
            }
        }

        Assert.True(woodInTheDiamond > 0, "no wood stood in any founders' diamond in twelve valleys — the guard proves nothing");
    }

    [Fact]
    public void TheHomeBrushSkipsAnotherBuildingsGroundAndTheInsideOfAFence()
    {
        (SimWorld world, Workplace barn) = AFencedPasture();
        List<GridPos> pasture = PastureOf(world, barn);

        foreach (GridPos tile in pasture)
        {
            PlacementVerdict verdict = world.CanPaintResidential(tile);
            Assert.False(verdict.Allowed, $"home paint allowed on the barn's pasture at {tile}");
            Assert.Contains("homes are not painted over ground a building works", verdict.Reason);
            Assert.False(world.PaintResidential(tile).Allowed);
            Assert.False(world.Zones.IsResidential(tile), $"{tile} took the paint");
        }

        // The gate's lane tile outside the pasture is inside the fence (it is the gate's), and nobody's work ground.
        var lane = new List<GridPos>();
        for (int y = barn.Tile.Y - 40; y <= barn.Tile.Y + 40; y++)
        {
            for (int x = barn.Tile.X - 40; x <= barn.Tile.X + 40; x++)
            {
                var t = new GridPos(x, y);
                if (world.Map.Contains(t) && world.InsideAFence(t) && world.Zones.WorkGroundOwner(t) == 0)
                {
                    lane.Add(t);
                }
            }
        }

        Assert.NotEmpty(lane);
        foreach (GridPos tile in lane)
        {
            Assert.Equal("That is inside a barn's fence — homes are not painted there.", world.CanPaintResidential(tile).Reason);
        }

        // ⚠️ Not a blanket refusal: open grass beside the pasture still takes the paint.
        var pastureSet = new HashSet<GridPos>(pasture);
        bool besideTakes = pasture
            .SelectMany(p => new[] { new GridPos(p.X + 1, p.Y), new GridPos(p.X - 1, p.Y), new GridPos(p.X, p.Y + 1), new GridPos(p.X, p.Y - 1) })
            .Where(t => !pastureSet.Contains(t) && !world.AnotherBuildingsGround(t) && world.WhatStandsAt(t) is null)
            .Any(t => world.CanPaintResidential(t).Allowed);
        Assert.True(besideTakes, "no open tile beside the pasture takes home paint — the guard proves nothing");
    }

    [Fact]
    public void ANewHousesPlotNeverReachesIntoAFenceAndItsYardGoesRoundWorkGround()
    {
        (SimWorld world, Workplace barn) = AFencedPasture();
        List<GridPos> pasture = PastureOf(world, barn);
        int x0 = pasture.Min(p => p.X) - 5, x1 = pasture.Max(p => p.X) + 5, y0 = pasture.Min(p => p.Y) - 5, y1 = pasture.Max(p => p.Y) + 5;

        // Paint laid before the rule (old saves keep theirs): straight onto the zone, pasture and all.
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                var t = new GridPos(x, y);
                if (world.Map.Contains(t) && world.Map.TerrainAt(t) is Terrain.Grass or Terrain.Forest && world.WhatStandsAt(t) is null)
                {
                    world.Zones.SetResidential(t, true);
                }
            }
        }

        Household family = AFamily(world);
        int reachedIn = 0, sites = 0;
        foreach (GridPos front in world.Zones.WholeResidentialTiles.ToList())
        {
            if (front.X < x0 || front.X > x1 || front.Y < y0 || front.Y > y1)
            {
                continue;
            }

            foreach (Angle facing in PlotShape.Quarters)
            {
                PlotShape plot = world.PlotFor(front, facing, family.Id);
                int lost = Household.TilesClippedOff(world, plot);
                bool intoAFence = plot.Tiles.Any(world.InsideAFence) || plot.Lane.Any(world.InsideAFence) || world.InsideAFence(plot.Doorstep);
                reachedIn += intoAFence ? 1 : 0;
                if (lost < 0)
                {
                    continue;
                }

                sites++;
                Assert.False(intoAFence, $"a plot at {front} facing {facing} reaches into the fence and was not refused");
                Assert.DoesNotContain(plot.House, world.AnotherBuildingsGround);
                List<GridPos> fenced = world.FencedTilesFor(plot);
                Assert.DoesNotContain(fenced, world.AnotherBuildingsGround);
            }
        }

        Assert.True(reachedIn > 0, "no plot reached into the fence — the pose proves nothing");
        Assert.True(sites > 0, "no plot could be taken at all");

        // And the chooser's own pick, marked: nothing of it inside the fence or on the pasture.
        HomeSite site = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
        world.MarkHome(family.Id, site);
        Assert.DoesNotContain(family.FencedTiles, world.AnotherBuildingsGround);
    }

    /// <summary>Unfenced work ground (a pasture not yet fenced) clips a yard as the paint does: a smaller yard, counted short, never fenced over.</summary>
    [Fact]
    public void AYardGoesRoundUnfencedWorkGroundAndIsCountedShort()
    {
        (SimWorld world, Workplace barn) = PastureFenceTests.ABarnWithPasture();
        List<GridPos> pasture = PastureOf(world, barn);
        Assert.DoesNotContain(pasture, world.InsideAFence);
        int x0 = pasture.Min(p => p.X) - 5, x1 = pasture.Max(p => p.X) + 5, y0 = pasture.Min(p => p.Y) - 5, y1 = pasture.Max(p => p.Y) + 5;
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                var t = new GridPos(x, y);
                if (world.Map.Contains(t) && world.Map.TerrainAt(t) is Terrain.Grass or Terrain.Forest && world.WhatStandsAt(t) is null)
                {
                    world.Zones.SetResidential(t, true);
                }
            }
        }

        Household family = AFamily(world);
        int round = 0;
        foreach (GridPos front in world.Zones.WholeResidentialTiles.ToList())
        {
            if (front.X < x0 || front.X > x1 || front.Y < y0 || front.Y > y1)
            {
                continue;
            }

            foreach (Angle facing in PlotShape.Quarters)
            {
                PlotShape plot = world.PlotFor(front, facing, family.Id);
                int lost = Household.TilesClippedOff(world, plot);
                if (lost < 0)
                {
                    continue;
                }

                Assert.DoesNotContain(plot.House, world.AnotherBuildingsGround);
                int onTheGround = plot.Tiles.Count(t => world.Zones.WorkGroundOwner(t) != 0);
                if (onTheGround == 0)
                {
                    continue;
                }

                round++;
                List<GridPos> fenced = world.FencedTilesFor(plot);
                Assert.DoesNotContain(fenced, world.AnotherBuildingsGround);
                Assert.True(lost - plot.Unreached >= onTheGround, $"a yard at {front} lost {lost - plot.Unreached}, with {onTheGround} on the pasture");
            }
        }

        Assert.True(round > 0, "no plot's yard reached the pasture — the pose proves nothing");
    }
}

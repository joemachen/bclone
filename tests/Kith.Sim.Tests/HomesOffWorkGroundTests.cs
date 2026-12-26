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

    /// <summary>
    /// ⛔ <b>Nor does a corner of the house itself reach over the fence</b> (D1398): at any of the 64 turns, a house whose drawn rectangle
    /// reaches a fenced tile is refused, though every tile it stands on is outside.
    /// </summary>
    [Fact]
    public void NoHouseReachesOverAPasturesFence()
    {
        (SimWorld world, Workplace barn) = AFencedPasture();
        List<GridPos> pasture = PastureOf(world, barn);
        int x0 = pasture.Min(p => p.X) - 4, x1 = pasture.Max(p => p.X) + 4, y0 = pasture.Min(p => p.Y) - 4, y1 = pasture.Max(p => p.Y) + 4;
        var round = Enumerable.Range(y0, y1 - y0 + 1).SelectMany(y => Enumerable.Range(x0, x1 - x0 + 1).Select(x => new GridPos(x, y)))
            .Where(t => world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Grass && world.WhatStandsAt(t) is null).ToList();
        round.ForEach(t => world.Zones.SetResidential(t, true));
        Household family = AFamily(world);
        int cornersOver = 0, taken = 0;
        foreach (GridPos front in round)
        {
            for (int k = 0; k < 64; k++)
            {
                Angle facing = Angle.FromTurnFraction(k, 64);
                PlotShape plot = world.PlotFor(front, facing, family.Id);
                bool over = world.HomeFootprintAt(front, facing).ReachedTiles().Any(world.InsideAFence);
                cornersOver += over && !plot.Tiles.Any(world.InsideAFence) && !plot.Lane.Any(world.InsideAFence) ? 1 : 0;
                if (Household.TilesClippedOff(world, plot) >= 0)
                {
                    taken++;
                    Assert.False(over, $"A house at {front} turned {k}/64 reaches over the pasture's fence.");
                }
            }
        }

        Assert.True(cornersOver > 0 && taken > 0, $"{cornersOver} corners over the fence and {taken} plots taken: nothing was posed.");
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

    /// <summary>The sub-tiles of a tile whose home paint is still on.</summary>
    private static int HomePaintOn(SimWorld world, GridPos tile) =>
        Enumerable.Range(0, world.Zones.ResidentialSub.Count)
            .Count(i => world.Zones.ResidentialSub[i] && world.Zones.SubPositionOf(i).Tile == tile);

    /// <summary>
    /// ⭐ Work paint laid over home paint clears the home paint under it (Joe, 2026-12-22: <i>"Yes, clear it"</i>, D1365) — the other
    /// half of D1355's rule, so the two never lie on one tile: the home brush already skips a building's ground. A whole-tile stroke
    /// clears the tile; a sub-tile stroke clears that sub-tile alone; a refused stroke clears nothing; and a house already standing
    /// stays, its yard refusing the work paint (Joe: "Leave them", D1358).
    /// </summary>
    [Fact]
    public void WorkPaintLaidOverHomePaintClearsIt()
    {
        (SimWorld world, Workplace barn) = PastureFenceTests.ABarnWithPasture();
        var pasture = new HashSet<GridPos>(PastureOf(world, barn));
        List<GridPos> open = pasture
            .SelectMany(p => new[] { new GridPos(p.X + 1, p.Y), new GridPos(p.X - 1, p.Y), new GridPos(p.X, p.Y + 1), new GridPos(p.X, p.Y - 1) })
            .Distinct()
            .Where(t => !pasture.Contains(t) && world.CanPaintWorkGround(barn, t).Allowed && world.CanPaintResidential(t).Allowed)
            .Take(2)
            .ToList();
        Assert.True(open.Count == 2, "the pose: two open tiles beside the pasture that take either paint");

        // A whole tile: all sixteen sub-tiles of home paint go.
        GridPos whole = open[0];
        Assert.True(world.PaintResidential(whole).Allowed);
        Assert.Equal(SubTile.PerWholeTile, HomePaintOn(world, whole));
        Assert.True(world.PaintWorkGround(barn, whole).Allowed);
        Assert.Equal(0, HomePaintOn(world, whole));
        Assert.False(world.Zones.IsResidential(whole));
        Assert.Equal(barn.Id, world.Zones.WorkGroundOwner(whole));

        // One sub-tile: that one goes, the other fifteen stay.
        GridPos part = open[1];
        Assert.True(world.PaintResidential(part).Allowed);
        world.PaintWorkGround(barn, SubTile.Of(part, 1, 2));
        Assert.Equal(SubTile.PerWholeTile - 1, HomePaintOn(world, part));

        // A refused stroke clears nothing: home paint laid on water before any rule, the work brush refused there.
        GridPos water = Enumerable.Range(0, world.Map.Width * world.Map.Height)
            .Select(i => new GridPos(i % world.Map.Width, i / world.Map.Width))
            .First(t => world.Map.TerrainAt(t) == Terrain.Water);
        world.Zones.SetResidential(water, true);
        Assert.False(world.PaintWorkGround(barn, water).Allowed);
        Assert.Equal(SubTile.PerWholeTile, HomePaintOn(world, water));

        // A house already standing stays: its yard refuses the work paint, and its home paint and family are untouched.
        Household family = world.Households.First(h => world.HomeFootprintOf(h) is not null);
        GridPos home = world.Map.FoundingSite;
        home = Enumerable.Range(-30, 61).SelectMany(dy => Enumerable.Range(-30, 61).Select(dx => new GridPos(home.X + dx, home.Y + dy)))
            .First(t => world.Map.Contains(t) && world.HouseholdAt(t) == family && world.Zones.IsResidential(t));
        int before = HomePaintOn(world, home);
        Assert.False(world.PaintWorkGround(barn, home).Allowed);
        Assert.Equal(before, HomePaintOn(world, home));
        Assert.Same(family, world.HouseholdAt(home));
    }
}

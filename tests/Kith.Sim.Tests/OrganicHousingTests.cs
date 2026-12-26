using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// Organic housing — a home is a house in a plot, facing a lane (D386, `specs/organic-housing.md`).
/// </summary>
/// <remarks>
/// Joe's picture, from a <i>Foundation</i> screenshot: *each in its own fenced irregular yard,
/// packed like fields, with dirt lanes between them, houses facing the lane.* These guards read
/// the plot layer the chooser writes and the geometry it is derived from.
/// </remarks>
public sealed class OrganicHousingTests
{
    private readonly ITestOutputHelper _output;

    public OrganicHousingTests(ITestOutputHelper output) => _output = output;

    /// <summary>The village fixture's valley <b>without the quarry's extra seams</b> (D434).</summary>
    /// <remarks>
    /// ⚠️ Re-posed, not re-tuned: these guards are about houses, and each finds a bare square of
    /// grass beside the founding to site them in. With 35 % woodland such squares are scarce, and
    /// the eight stone seams the quarry added took the one they had been landing on — widening the
    /// search moved three of them onto ground twenty tiles out, where a house faces the village for
    /// other reasons. So the valley they pose is the one they were written against. Ore has its
    /// own guards (<c>SeamsTests</c>).
    /// </remarks>
    private static SimConfig Config => VillageFixtures.Village with { ExtraStoneSeams = 0, ExtraIronSeams = 0 };

    private static SimWorld Bare(SimConfig? config = null, InMemoryLogSink? log = null)
    {
        SimWorld world = SimFactory.CreatePhase0(config ?? Config, log ?? new InMemoryLogSink()).World;
        ZoneMap zones = world.Zones;
        for (int i = 0; i < zones.Residential.Count; i++)
        {
            if (zones.Residential[i])
            {
                zones.SetResidential(zones.PositionOf(i), false);
            }
        }

        return world;
    }

    /// <summary>A bare, reachable square of grass of this half-width about a centre, at least this far from a site.</summary>
    internal static GridPos ABareSquareAtLeast(SimWorld world, GridPos site, int tilesAway, int half)
    {
        for (int radius = tilesAway; radius < tilesAway + 20; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (at.ManhattanDistanceTo(site) < tilesAway || !world.TravelCost.CanReach(site, at))
                    {
                        continue;
                    }

                    bool bare = true;
                    for (int by = -half; by <= half && bare; by++)
                    {
                        for (int bx = -half; bx <= half && bare; bx++)
                        {
                            var tile = new GridPos(at.X + bx, at.Y + by);
                            bare = world.Map.Contains(tile)
                                && world.Map.TerrainAt(tile) == Terrain.Grass
                                && !world.SomethingStandsAt(tile);
                        }
                    }

                    if (bare)
                    {
                        return at;
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException($"No bare reachable square of half-width {half} near {site}.");
    }

    /// <summary>A roofless household added to the village, so <c>MarkHome</c> has somebody to site for.</summary>
    private static Household ANewFamily(SimWorld world, string name)
    {
        var family = new Household
        {
            Stockpile = world.NewStockpile(),
            Id = 900 + world.Households.Count,
            Surname = name,
        };
        world.Households.Add(family);
        return family;
    }

    private static void Paint(SimWorld world, GridPos centre, int half, bool painted = true)
    {
        for (int dy = -half; dy <= half; dy++)
        {
            for (int dx = -half; dx <= half; dx++)
            {
                world.Zones.SetResidential(new GridPos(centre.X + dx, centre.Y + dy), painted);
            }
        }
    }

    /// <summary>
    /// ⭐ A turned 2×1 covers exactly its two tiles at every facing, and the pair is the plot's
    /// house pair (§5: the D382 anchor rule applied to the turned extent).
    /// </summary>
    /// <remarks>
    /// D331 showed the centre rule slipping on a turned building; an even extent anchored west
    /// and then turned a quarter claims four tiles. Red with <c>HomeAnchorOn</c> reading the extent
    /// unturned: the east and west facings cover four.
    /// </remarks>
    [Fact]
    public void ATurnedHouseCoversExactlyItsTwoTiles()
    {
        SimWorld world = Bare();
        var front = new GridPos(3, 5);
        foreach (Angle facing in PlotShape.Quarters)
        {
            Footprint house = world.HomeFootprintAt(front, facing);
            List<GridPos> covered = house.CoveredTiles();
            PlotShape plot = world.PlotFor(front, facing, householdId: 7);

            _output.WriteLine($"facing {facing}: {string.Join(" ", covered)}; door {plot.Door}");
            Assert.Equal(2, covered.Count);
            Assert.Contains(front, covered);
            foreach (GridPos tile in plot.House)
            {
                Assert.Contains(tile, covered);
            }

            // The tile it is filed under is the front tile — every finder keys on it (D382).
            Assert.Equal(front, house.Origin.ToTile());

            // The door is the lane tile the facing points at, and the view's convention agrees:
            // the local north edge turned by the facing is the lane direction.
            GridPos toLane = PlotShape.LaneDirection(facing);
            Assert.Equal(new GridPos(front.X + toLane.X, front.Y + toLane.Y), plot.Door);
            Point turned = new Point(Fixed.Zero, -Fixed.One).RotatedBy(facing);
            Assert.Equal(Fixed.FromInt(toLane.X), turned.X);
            Assert.Equal(Fixed.FromInt(toLane.Y), turned.Y);
        }
    }

    /// <summary>⛔ A house goes round a seam (B5, D497 — §3.3), as a farm's ground does (D491).</summary>
    /// <remarks>
    /// Posed on the chooser's own first pick: the same painted square is asked twice, the second
    /// time with a seam under the far tile of the house it chose. Red with <c>TilesClippedOff</c> not
    /// asking for seams — the chooser takes the same tiles again, seam and all.
    /// </remarks>
    [Theory]
    [InlineData(Terrain.Rock)]
    [InlineData(Terrain.IronDeposit)]
    public void AHouseGoesRoundASeam(Terrain seam)
    {
        SimWorld world = Bare();
        GridPos centre = ABareSquareAtLeast(world, world.Map.FoundingSite, 1, 3);
        Paint(world, centre, 3);
        Household family = ANewFamily(world, "Ashford");

        HomeSite first = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
        // Under the house's OTHER tile only: the front is grass, so only the plot's own house-tile
        // check can see the seam (a pose with both tiles seamed is caught by the front check first,
        // and scored zero against this one).
        List<GridPos> under = world.HomeFootprintAt(first.Front, first.Facing).CoveredTiles()
            .Where(t => t != first.Front).ToList();
        Assert.Single(under);
        world.SetTerrain(under[0], seam);

        HomeSite second = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
        List<GridPos> now = world.HomeFootprintAt(second.Front, second.Facing).CoveredTiles();
        _output.WriteLine($"first {first.Front} facing {first.Facing} on {string.Join(" ", under)}; "
            + $"with {seam} there, {second.Front} facing {second.Facing} on {string.Join(" ", now.Select(t => $"{t}={world.Map.TerrainAt(t)}"))}");

        Assert.All(now, t => Assert.False(TerrainRules.IsSeam(world.Map.TerrainAt(t)), $"The house stands on {seam} at {t}."));
        Assert.Null(ASeamTheHouseReaches(world, world.HomeFootprintAt(second.Front, second.Facing)));
    }

    /// <summary>
    /// ⛔ A TURNED HOUSE DOES NOT REACH ONTO A SEAM EITHER (D557, Joe: <i>"house was built on a stone node. shouldn't be
    /// possible."</i>). The seam check read the tiles whose <em>centre</em> the house covers, and a house turned to any
    /// 1/64 reaches into tiles whose centre it does not — so a tilted house stood half on stone, legally. Posed at three
    /// turns that are not quarters: a stone tile the rectangle reaches and does not cover refuses the plot.
    /// </summary>
    [Fact]
    public void ATurnedHouseDoesNotReachOntoASeam()
    {
        int posed = 0;
        for (int sixteenth = 1; sixteenth <= 3; sixteenth++)
        {
            SimWorld world = Bare();
            GridPos centre = ABareSquareAtLeast(world, world.Map.FoundingSite, 1, 4);
            Paint(world, centre, 4);
            Household family = ANewFamily(world, "Ashford");
            Angle facing = Angle.FromTurnFraction(sixteenth, 16);
            PlotShape plot = world.PlotFor(centre, facing, family.Id);
            Footprint house = world.HomeFootprintAt(centre, facing);
            if (Household.TilesClippedOff(world, plot) < 0)
            {
                continue;
            }

            GridPos? reached = null;
            for (int dy = -2; dy <= 2 && reached is null; dy++)
            {
                for (int dx = -2; dx <= 2 && reached is null; dx++)
                {
                    var tile = new GridPos(centre.X + dx, centre.Y + dy);
                    if (!plot.House.Contains(tile) && house.Overlaps(Footprint.OneTile(tile)))
                    {
                        reached = tile;
                    }
                }
            }

            if (reached is not GridPos stone)
            {
                continue;
            }

            world.SetTerrain(stone, Terrain.Rock);
            _output.WriteLine($"facing {sixteenth}/16: the house covers {string.Join(" ", plot.House)} and reaches {stone}");
            Assert.Equal(-1, Household.TilesClippedOff(world, plot));
            posed++;
        }

        Assert.True(posed > 0, "No turn of the house reached a tile it does not cover, so nothing was posed.");
    }

    /// <summary>A seam tile whose square the house's own rectangle overlaps — touching is apart — or null.</summary>
    private static GridPos? ASeamTheHouseReaches(SimWorld world, Footprint house)
    {
        GridPos at = house.Origin.ToTile();
        for (int dy = -3; dy <= 3; dy++)
        {
            for (int dx = -3; dx <= 3; dx++)
            {
                var tile = new GridPos(at.X + dx, at.Y + dy);
                if (world.Map.Contains(tile) && TerrainRules.IsSeam(world.Map.TerrainAt(tile)) && house.Overlaps(Footprint.OneTile(tile)))
                {
                    return tile;
                }
            }
        }

        return null;
    }

    /// <summary>⭐ Homes land that is all seam says so, in words the player can act on.</summary>
    /// <remarks>Red with the cheap pass not counting seams: the sentence names no seam.</remarks>
    [Fact]
    public void AFamilyWithOnlySeamsSaysSo()
    {
        SimWorld world = Bare();
        GridPos centre = ABareSquareAtLeast(world, world.Map.FoundingSite, 1, 3);
        Paint(world, centre, 3);
        for (int dy = -3; dy <= 3; dy++)
        {
            for (int dx = -3; dx <= 3; dx++)
            {
                world.SetTerrain(new GridPos(centre.X + dx, centre.Y + dy), Terrain.Rock);
            }
        }

        Household family = ANewFamily(world, "Ashford");
        Household.NoRoomToBuildException refused = Assert.Throws<Household.NoRoomToBuildException>(
            () => Household.ChooseSite(world, world.Map.FoundingSite, family.Id));
        _output.WriteLine(refused.Message);

        Assert.Contains("on a stone or iron seam", refused.Message);
    }

    /// <summary>
    /// ⭐ A home is a house in a plot: 3×3 tiles of the household's, the house on the front row,
    /// and the lane across the front nobody's (§3.1–3.2).
    /// </summary>
    [Fact]
    public void AHomeIsAHouseInAPlotWithALaneAcrossItsFront()
    {
        SimWorld world = Bare();
        GridPos centre = ABareSquareAtLeast(world, world.Map.FoundingSite, 1, 2);
        Paint(world, centre, 2);

        Household family = ANewFamily(world, "Ashford");
        HomeSite site = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
        world.MarkHome(family.Id, site);
        _output.WriteLine($"{site.Front} facing {site.Facing}: {site.WhyHere}");

        PlotShape plot = world.PlotFor(site.Front, site.Facing, family.Id);
        Assert.True(plot.Tiles.Count > plot.House.Count, "The plot is the house alone — no yard.");
        foreach (GridPos tile in plot.Tiles)
        {
            Assert.Equal(family.Id, world.Zones.PlotOwner(tile));
        }

        foreach (GridPos tile in plot.Lane)
        {
            Assert.Equal(0, world.Zones.PlotOwner(tile));
            Assert.True(world.Zones.IsLane(tile), $"{tile} across the front is not a lane.");
        }

        Assert.Equal(site.WhyHere, family.WhyHere);
        Assert.Contains("facing ", family.WhyHere);
    }

    /// <summary>
    /// ⛔ The plot is the household's from the marking (§3.4): a second family choosing next day
    /// takes none of it and none of its lane.
    /// </summary>
    /// <remarks>
    /// D386 asserted the second plot also SHARED A SIDE with the first — the packing D404 and D411
    /// took away (§9.5 P2: a hashed gap between yards). The claim is what is left, and it is the
    /// half that was always the point.
    /// </remarks>
    [Fact]
    public void TheNextPlotKeepsOffTheFirstsGroundAndLane()
    {
        SimWorld world = Bare();
        GridPos centre = ABareSquareAtLeast(world, world.Map.FoundingSite, 1, 5);
        Paint(world, centre, 5);

        Household first = ANewFamily(world, "Ashford");
        Household second = ANewFamily(world, "Byrne");
        HomeSite a = Household.ChooseSite(world, world.Map.FoundingSite, first.Id);
        world.MarkHome(first.Id, a);
        HomeSite b = Household.ChooseSite(world, world.Map.FoundingSite, second.Id);
        world.MarkHome(second.Id, b);
        _output.WriteLine($"first {a.Front} facing {a.Facing}: {a.WhyHere}");
        _output.WriteLine($"second {b.Front} facing {b.Facing}: {b.WhyHere}");

        PlotShape plotA = world.PlotFor(a.Front, a.Facing, first.Id);
        PlotShape plotB = world.PlotFor(b.Front, b.Facing, second.Id);

        foreach (GridPos tile in plotB.Tiles)
        {
            Assert.DoesNotContain(tile, plotA.Tiles);
            Assert.DoesNotContain(tile, plotA.Lane);
        }
    }

    /// <summary>
    /// ⭐ A household's yard, setback and gap are a hash of the household, not a draw (§9.5): every
    /// value each range holds is reached, and the same valley twice sites the same houses.
    /// </summary>
    [Fact]
    public void TheYardIsHashedNotDrawn()
    {
        foreach ((int salt, IReadOnlyList<int> values) in new[]
        {
            (PlotShape.SideSalt, Config.HomeYardSideQuarters),
            (PlotShape.OtherSideSalt, Config.HomeYardOtherSideQuarters),
            (PlotShape.BackSalt, Config.HomeYardBackQuarters),
            (PlotShape.SetbackSalt, Config.HomeSetbackQuarters),
            (PlotShape.GapSalt, Config.HomeGapTiles),
        })
        {
            var seen = new HashSet<int>();
            for (int id = 1; id <= 64; id++)
            {
                seen.Add(PlotShape.ByHash(id, salt, values));
            }

            _output.WriteLine($"salt {salt}: {string.Join(", ", seen.OrderBy(v => v))} of {string.Join(", ", values)}");
            Assert.Equal(values.Count, seen.Count);
        }

        SimWorld once = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        SimWorld twice = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        for (int i = 0; i < once.Households.Count; i++)
        {
            Assert.Equal(once.Households[i].HomePosition, twice.Households[i].HomePosition);
            Assert.Equal(once.Households[i].HomeFacing, twice.Households[i].HomeFacing);
            Assert.Equal(once.Households[i].FencedTiles, twice.Households[i].FencedTiles);
        }
    }

    /// <summary>The facing is in the hash (§4): turn a house and the fingerprint moves.</summary>
    [Fact]
    public void TheFacingIsHashed()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        Household family = world.Households[0];
        Assert.True(family.HasHome, "The founders have no house, so there is nothing to turn.");

        ulong before = StateHash.Compute(world);
        family.HomeFacing += Angle.Right;
        ulong after = StateHash.Compute(world);
        Assert.NotEqual(before, after);
    }

    /// <summary>
    /// A dead family's house hands its plot on with it (§3.5), and a pulled-down house frees
    /// the plot and the lane.
    /// </summary>
    [Fact]
    public void APlotGoesWithTheHouseAndComesFreeWithIt()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Household family = world.Households[0];
        Assert.True(family.HasHome);
        GridPos front = family.HomeTile!.Value;
        PlotShape plot = world.PlotFor(front, family.HomeFacing, family.Id);
        Assert.Equal(family.Id, world.Zones.PlotOwner(front));

        // The founders' houses stand at the founding, so their plots are claimed there too.
        int claimed = 0;
        foreach (Household household in world.Households)
        {
            if (household.HomeTile is GridPos tile && world.Zones.PlotOwner(tile) == household.Id)
            {
                claimed++;
            }
        }

        Assert.Equal(world.Households.Count, claimed);

        // Hand it on: the roofless family takes the empty house, and the plot with it. ⚠️ The plot
        // is what was FENCED (D388), not the proposal's rectangle — since D411 a turned yard is
        // clipped by the founding's buildings more often than a square one was, and this guard
        // walked the rectangle.
        var heir = new Household { Stockpile = world.NewStockpile(), Id = 900, Surname = "Heir" };
        world.Zones.HandPlotOn(family.Id, heir.Id);
        foreach (GridPos tile in family.FencedTiles)
        {
            Assert.Equal(heir.Id, world.Zones.PlotOwner(tile));
        }

        Assert.True(world.Zones.IsLane(plot.Door));

        // And free: nothing owns the ground, the lane is a lane no more.
        Assert.Equal(family.FencedTiles.Count, world.Zones.ReleasePlot(heir.Id));
        foreach (GridPos tile in family.FencedTiles)
        {
            Assert.Equal(0, world.Zones.PlotOwner(tile));
        }

        Assert.False(world.Zones.IsLane(plot.Door));
    }

    /// <summary>
    /// The fixture village takes plots as it grows — four or more by year forty — and how many
    /// lane tiles have a house facing back across them is read out, not asserted: whether rows
    /// form is the picture, and the picture is Joe's (D352).
    /// </summary>
    [Fact]
    public void TheVillageTakesPlotsAsItGrows()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;

        // Let the fixture build itself for a while: the founders' houses and whatever follows.
        loop.Step(Config.TicksPerYear * 40);

        int facingPairs = 0;
        int plots = 0;
        foreach (Household a in world.Households)
        {
            if (a.HomeTile is not GridPos frontA)
            {
                continue;
            }

            plots++;
            PlotShape plotA = world.PlotFor(frontA, a.HomeFacing, a.Id);
            foreach (GridPos lane in plotA.Lane)
            {
                // Who is across this lane tile — the plot beyond it, one further along the facing.
                GridPos toLane = PlotShape.LaneDirection(a.HomeFacing);
                var across = new GridPos(lane.X + toLane.X, lane.Y + toLane.Y);
                int owner = world.Zones.PlotOwner(across);
                if (owner == 0 || owner == a.Id || world.FindHousehold(owner) is not Household b || !b.HasHome)
                {
                    continue;
                }

                GridPos theirs = PlotShape.LaneDirection(b.HomeFacing);
                if (theirs.X == -toLane.X && theirs.Y == -toLane.Y)
                {
                    facingPairs++;
                }
            }
        }

        _output.WriteLine($"{plots} plots at year 40; {facingPairs} lane tiles with a house facing back across them.");
        Assert.True(plots >= 4, $"Only {plots} plots in forty years — nothing to read.");
    }

    // ---------------------------------------------------------------
    //  D411 — a village, not a street (`organic-housing.md §9`)
    // ---------------------------------------------------------------

    /// <summary>A painted square far from the village's walks, with ground worn along these tiles.</summary>
    /// <remarks>
    /// ⚠️ Eight tiles each way, and the paths posed well inside it. The chooser takes the shortest
    /// walk, which is the paint's edge nearest the village; a path run out to that edge puts the
    /// best site where its yard hangs over unpainted ground, and the square facing that loses less
    /// of it is right to win — found by <c>AHouseFacesThePathInFrontOfIt</c>'s first run.
    /// </remarks>
    private static (SimWorld World, GridPos Centre) ASquareWithAPath(
        Func<GridPos, IEnumerable<GridPos>> path, SimConfig? config = null, int bareHalf = 6, InMemoryLogSink? log = null)
    {
        SimWorld world = Bare(config, log);

        // ⚠️ CLEAR OF EVERY BUILDING BY THE PAINT AND A LANE, NOT TWELVE FROM THE FOUNDING (D473).
        // The square is painted eight wide, so twelve from the founding site could put its edge
        // beside the founders' houses — and on the fixture's per-stage valley it did: every family
        // "faced the path to the north", the Weavers' lane, and none of these guards was reading
        // the path it had laid. Far from the village's walks means nothing stands within the paint
        // and a lane of it.
        // `bareHalf`: how far out from the centre the ground must be bare grass — see the yard guard.
        GridPos centre = ABareSquareAtLeast(world, world.Map.FoundingSite, 12, bareHalf);
        for (int away = 14; NothingStandsWithin(world, centre, 12) is false; away += 2)
        {
            centre = ABareSquareAtLeast(world, world.Map.FoundingSite, away, bareHalf);
        }

        Paint(world, centre, 8);
        foreach (GridPos tile in path(centre))
        {
            world.Paths.Tread(tile, 200);
        }

        return (world, centre);
    }

    /// <summary>Whether no building stands within <paramref name="reach"/> tiles (each way) of a centre.</summary>
    private static bool NothingStandsWithin(SimWorld world, GridPos centre, int reach)
    {
        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                if (world.SomethingStandsAt(new GridPos(centre.X + dx, centre.Y + dy)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// A village centre due west of a square, far enough that every house sites on the square's west edge.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>POSED, NOT FOUND (D543).</b> The facing guards passed with the founding lying about due west of the square
    /// the helper found. D543's seam draws reshuffled the fixture's valley and the nearest bare square came out
    /// south-east of the village, where the house nearest the village stands on the paint's corner: a diagonal facing
    /// swings its second tile off the paint (`TilesClippedOff`), so every house fell back to a compass point. The
    /// chooser takes the village centre as an argument, so these guards state it.
    /// </remarks>
    private static GridPos DueWestOf(GridPos centre) => new(centre.X - 30, centre.Y);

    /// <summary>Site this many families one after another, as a growing village would.</summary>
    private List<HomeSite> SiteFamilies(SimWorld world, int families, GridPos? village = null)
    {
        var sites = new List<HomeSite>();
        for (int i = 0; i < families; i++)
        {
            Household family = ANewFamily(world, "F" + i);
            HomeSite site = Household.ChooseSite(world, village ?? world.Map.FoundingSite, family.Id);
            world.MarkHome(family.Id, site);
            _output.WriteLine($"{family.Name} at {site.Front} facing {site.Facing.Raw}: {site.WhyHere}");
            sites.Add(site);
        }

        return sites;
    }

    /// <summary>The smaller way round between two facings, in raw turns (65,536 a whole turn).</summary>
    private static int TurnBetween(Angle a, Angle b)
    {
        int turn = (ushort)(a.Raw - b.Raw);
        return System.Math.Min(turn, 65536 - turn);
    }

    /// <summary>
    /// ⭐⭐ Houses face the path in front of them, at whatever angle it lies — not at a compass point
    /// (§9.5 P1, Joe with a Foundation screenshot: every house turned to the path before it).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A worn path on the diagonal through an open square, and six families. Every house's door
    /// looks at a path — a step along its facing, from one to eight tiles out, lands within a tile of
    /// worn ground or of a lane some house already fronts (P1's paths) — and at least half are
    /// turned off the four quarters. Red with the facing
    /// snapped to the quarters, which is D388's chooser: no house off them.
    /// </para>
    /// <para>
    /// ⚠️ <b>"At the path", not "square to it", and a rate, not the first house.</b> The first
    /// draft asserted the first family faced the diagonal square on and failed against a right
    /// answer twice: the chooser takes the shortest walk — the paint's edge nearest the village —
    /// and from there the nearest stretch of the path lies at 79°, not 45° (D344: a claim about one
    /// case is a claim about that case).
    /// </para>
    /// </remarks>
    [Fact]
    public void HousesFaceThePathInFrontOfThem()
    {
        (SimWorld world, GridPos centre) = ASquareWithAPath(c =>
            Enumerable.Range(-7, 15).Select(k => new GridPos(c.X + k, c.Y + k)));

        List<HomeSite> sites = SiteFamilies(world, 6, DueWestOf(centre));
        int offTheQuarters = 0;
        foreach (HomeSite site in sites)
        {
            if (site.Facing.Raw % 16384 != 0)
            {
                offTheQuarters++;
            }

            Point from = Point.CentreOf(site.Front);
            Point step = new Point(Fixed.Zero, -Fixed.FromInt(1)).RotatedBy(site.Facing);
            bool looksAtIt = false;
            for (int k = 1; k <= 8 && !looksAtIt; k++)
            {
                GridPos ahead = (from + new Point(step.X * Fixed.FromInt(k), step.Y * Fixed.FromInt(k))).ToTile();
                for (int dy = -1; dy <= 1 && !looksAtIt; dy++)
                {
                    for (int dx = -1; dx <= 1 && !looksAtIt; dx++)
                    {
                        var near = new GridPos(ahead.X + dx, ahead.Y + dy);
                        looksAtIt = world.Paths.At(near) >= world.Config.PathWornAt || world.Zones.IsLane(near);
                    }
                }
            }

            Assert.True(looksAtIt, $"The house at {site.Front}, facing {site.Facing.Raw}, looks at no path: {site.WhyHere}");
        }

        _output.WriteLine($"{offTheQuarters} of {sites.Count} turned off the four quarters.");
        // ⚠️ ONE OFF THE QUARTERS, NOT HALF — the price of doors, measured and accepted (D625, Joe: "keep D388
        // as it is ... record the house-siting and herd guards as measured costs"). Walks go through doors now
        // (`doors.md §4.4`) and the site chooser prices every plot by them; switching that one rule off
        // (`DoorsOnEverySide`) puts this guard back at its old bar, and neither siting rule of D622 moves it.
        // Measured: 1 of 6 (half or more before doors). Every house still looks at a path, asserted above.
        Assert.True(offTheQuarters >= 1, $"Only {offTheQuarters} of {sites.Count} houses are turned off a compass point.");
    }

    /// <summary>
    /// ⭐⭐ Houses along a bend turn with it (§9.5 P1): a village on a curved path faces many ways,
    /// and no one way is most of them.
    /// </summary>
    /// <remarks>
    /// A quarter circle of worn ground through the square and a dozen families. Stated over the
    /// dozen, not house by house (D344: a rate, not an "every"). Red with the facing snapped to the
    /// four quarters: four facings at most.
    /// </remarks>
    [Fact]
    public void HousesAlongABendTurnWithIt()
    {
        // ⚠️ THE BEND ON THE VILLAGE'S SIDE OF THE SQUARE (D473). The chooser fills a painted square
        // from the side nearest the village, and the arc bulges into one half of it; on the fixture's
        // per-stage valley the village lay opposite, the dozen houses filled the far corner facing
        // each other's lanes (five facings, six to the west) and never met the bend. Mirrored so the
        // bulge points at the village, the houses are sited along it — which is the question.
        GridPos village = MapGenerator.Generate(Config, Config.Seed).FoundingSite;
        (SimWorld world, _) = ASquareWithAPath(c =>
        {
            int fx = village.X < c.X ? -1 : 1;
            int fy = village.Y < c.Y ? -1 : 1;
            var arc = new List<GridPos>();
            for (int step = 0; step <= 24; step++)
            {
                double at = step * System.Math.PI / 48;
                arc.Add(new GridPos(
                    c.X + (fx * (-6 + (int)System.Math.Round(10 * System.Math.Sin(at)))),
                    c.Y + (fy * (6 - (int)System.Math.Round(10 * (1 - System.Math.Cos(at)))))));
            }

            return arc;
        });

        List<HomeSite> sites = SiteFamilies(world, 12);
        var faced = sites.GroupBy(s => s.Facing.Raw).Select(g => g.Count()).ToList();
        _output.WriteLine($"{faced.Count} facings among {sites.Count}; the most common holds {faced.Max()}");

        // ⚠️ FIVE WAYS, NOT SIX — the price of doors, measured and accepted (D625, Joe: "keep D388 as it is
        // ... record the house-siting and herd guards as measured costs"). Walks go through doors now
        // (`doors.md §4.4`) and the site chooser prices every plot by them; switching that one rule off
        // (`DoorsOnEverySide`) puts this guard back at its old bar, and neither siting rule of D622 moves it.
        // Measured: 5 facings among 12 (6 or more before doors).
        Assert.True(faced.Count >= 5, $"A dozen houses on a bend face only {faced.Count} ways.");
        Assert.True(faced.Max() * 2 <= sites.Count, $"{faced.Max()} of {sites.Count} face one way — a street.");
    }

    /// <summary>
    /// ⭐⭐ No row of three along a line (§9.2's column of five, Joe: *"NOT uniform rows of housing"*).
    /// </summary>
    /// <remarks>
    /// A straight worn path across the square and a dozen families, every one of whom would face it
    /// square on: no house has two others on its front line (within ¾ of a tile of it and six tiles
    /// along), facing its way. ⚠️ <b>It guards the outcome, not a term.</b> D412 built a row price
    /// (§9.5 P3) and this guard scored ZERO against it — as did the whole 18-seed layout arm: facing
    /// the path and the gap between yards already break rows. Joe: *"delete it."* What would turn this
    /// red is the lane-first facing D388 had.
    /// </remarks>
    [Fact]
    public void NoThirdHouseInALine()
    {
        (SimWorld world, _) = ASquareWithAPath(c =>
            Enumerable.Range(-8, 17).Select(k => new GridPos(c.X + k, c.Y)));

        SiteFamilies(world, 12);
        var houses = new List<(Point Centre, Angle Facing, string Name)>();
        foreach (Household household in world.Households)
        {
            foreach (Workplace place in world.Workplaces)
            {
                if (place.Construction is { Kind: BuildingKind.Home } plan && plan.ForHouseholdId == household.Id)
                {
                    houses.Add((place.Position, plan.Facing, household.Name));
                }
            }
        }

        foreach ((Point centre, Angle facing, string name) in houses)
        {
            int inLine = 0;
            foreach ((Point other, Angle theirs, string _) in houses)
            {
                if (other == centre || TurnBetween(theirs, facing) > 4096)
                {
                    continue;
                }

                Point local = (other - centre).RotatedBy(-facing);
                Fixed x = local.X < Fixed.Zero ? -local.X : local.X;
                Fixed y = local.Y < Fixed.Zero ? -local.Y : local.Y;
                if (y <= Fixed.FromRatio(3, 4) && x <= Fixed.FromInt(6))
                {
                    inLine++;
                }
            }

            Assert.True(inLine <= 1, $"The {name}s' house has {inLine} others on its front line, facing its way — a row.");
        }
    }

    /// <summary>
    /// ⭐ Where there is room, every house has a yard (§9.5 P4) — a turned rectangle rasterised on
    /// the grid does not get to leave a family with none.
    /// </summary>
    /// <remarks>
    /// Found on the first picture: most houses by a diagonal path stood with no yard, because a yard
    /// no gate reaches was dropped at no cost. Now an unreached yard tile is priced as a clipped one,
    /// and a facing that keeps half its yard is taken before one that does not. Red with the
    /// unreached tiles left out of <c>TilesClippedOff</c>.
    /// </remarks>
    [Fact]
    public void EveryHouseHasAYardWhereThereIsRoom()
    {
        // ⚠️ BARE AS FAR AS IT IS PAINTED, EIGHT, NOT SIX (D475): with the seams scattered, rock lay
        // inside the paint's last two tiles and a house there lost its yard to the stone ("1 tile of
        // yard") — which is not "where there is room". The other guards keep six: moving their square
        // turns a house on the paint's edge (a yard facing the village would lose half its ground, so
        // D411 turns it), a different premise from the one each asks about.
        (SimWorld world, _) = ASquareWithAPath(
            c => Enumerable.Range(-6, 13).Select(k => new GridPos(c.X + k, c.Y + k)), bareHalf: 8);

        SiteFamilies(world, 6);
        foreach (Household household in world.Households)
        {
            if (household.Id < 900)
            {
                continue;
            }

            int ground = world.Zones.PlotOf(household.Id).Count;
            _output.WriteLine($"{household.Name}: {ground} tiles of plot");
            Assert.True(ground >= 4, $"The {household.Name}s' house stands with {ground - 2} tiles of yard.");
        }
    }

    // ---------------------------------------------------------------
    //  D1398 — a yard of its own, and off the neighbours' (`organic-housing.md §3.7`)
    // ---------------------------------------------------------------

    /// <summary>The yard a house sited here would keep: the tiles its fence would hold beside the house's own.</summary>
    private static int YardOf(SimWorld world, GridPos front, Angle facing, int householdId)
    {
        PlotShape plot = world.PlotFor(front, facing, householdId);
        return world.FencedTilesFor(plot).Count(t => !plot.House.Contains(t));
    }

    /// <summary>
    /// A plot is the same shape wherever it stands (D1398), so the chooser shapes it once and moves it: at all 64 turns, for a dozen
    /// households and fronts on both sides of zero, the moved plot is the one shaped there.
    /// </summary>
    [Fact]
    public void APlotIsTheSameShapeWhereverItStands()
    {
        SimWorld world = Bare();
        foreach (GridPos front in new[] { new GridPos(7, 3), new GridPos(-1, -1), new GridPos(-38, 22), new GridPos(41, -57) })
        {
            for (int household = 1; household <= 12; household++)
            {
                for (int k = 0; k < 64; k++)
                {
                    Angle facing = Angle.FromTurnFraction(k, 64);
                    PlotShape moved = world.PlotFor(front, facing, household);
                    PlotShape shaped = world.ShapeThePlot(front, facing, household);
                    Assert.Equal(shaped.House, moved.House);
                    Assert.Equal(shaped.Tiles, moved.Tiles);
                    Assert.Equal(shaped.Lane, moved.Lane);
                    Assert.Equal((shaped.Front, shaped.Facing, shaped.Door, shaped.Doorstep, shaped.Unreached),
                        (moved.Front, moved.Facing, moved.Door, moved.Doorstep, moved.Unreached));
                }
            }
        }
    }

    /// <summary>The smallest yard is a count of tiles: none is allowed, fewer than none is refused by name (D1398).</summary>
    [Fact]
    public void ASmallestYardBelowNothingIsRefused()
    {
        (Config with { HomeSmallestYardTiles = 0 }).Validate();
        SimConfigException refused = Assert.Throws<SimConfigException>(() => (Config with { HomeSmallestYardTiles = -1 }).Validate());
        Assert.Contains("home_smallest_yard_tiles", refused.Message, StringComparison.Ordinal);
    }

    /// <summary>Every one of the 64 turns once, the path's own first and then the nearest to it (D1398).</summary>
    [Fact]
    public void EveryWayRoundIsAllSixtyFourTurnsNearestFirst()
    {
        foreach (int k in new[] { 0, 5, 40, 63 })
        {
            Angle toward = Angle.FromTurnFraction(k, 64);
            List<Angle> turns = Household.EveryWayRound(toward);
            Assert.Equal(64, turns.Select(t => t.Raw).Distinct().Count());
            Assert.Equal(64, turns.Count);
            Assert.Equal(toward, turns[0]);
            Assert.Equal(turns.Select(t => TurnBetween(t, toward)).OrderBy(t => t), turns.Select(t => TurnBetween(t, toward)));
        }
    }

    /// <summary>Asked by hand: whether any painted tile, at any of the 64 turns, takes a house whose fence would hold a yard.</summary>
    private static bool AYardFitsSomewhere(SimWorld world, int householdId)
    {
        foreach (GridPos front in world.Zones.WholeResidentialTiles.ToList())
        {
            for (int k = 0; k < 64; k++)
            {
                Angle facing = Angle.FromTurnFraction(k, 64);
                if (Household.TilesClippedOff(world, world.PlotFor(front, facing, householdId)) >= 0
                    && !world.SomethingOverlaps(world.HomeFootprintAt(front, facing))
                    && world.GateOpensAt(front, facing, householdId, out int kept) && kept >= Config.HomeSmallestYardTiles
                    && world.WhatThisWouldWallOff(world.HomeFootprintAt(front, facing), world.TrialFence(front, facing, householdId)) is null)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐⭐ <b>A family walks further for a yard</b> (D1398, Joe's Millbrook: the Crofts took two bare tiles six from the store with no
    /// yard, and the paint had yards further on). Two painted tiles nearest the village, a house's worth and nothing beside it, and a
    /// square further off: the house goes to the square and keeps a yard.
    /// </summary>
    [Fact]
    public void AFamilyWalksFurtherForAYard()
    {
        var log = new InMemoryLogSink();
        (SimWorld world, GridPos centre) = ASquareWithAPath(_ => Array.Empty<GridPos>(), log: log);
        GridPos site = world.Map.FoundingSite;
        GridPos near = Enumerable.Range(1, 12).SelectMany(r => Enumerable.Range(-r, (2 * r) + 1).Select(dx => new GridPos(site.X + dx, site.Y + r)))
            .First(t => new[] { 0, 1, 2 }.All(dy => new[] { -2, -1, 0, 1 }.All(dx => world.Map.TerrainAt(new GridPos(t.X + dx, t.Y + dy)) == Terrain.Grass
                && !world.SomethingStandsAt(new GridPos(t.X + dx, t.Y + dy)) && world.Zones.PlotOwner(new GridPos(t.X + dx, t.Y + dy)) == 0
                && !world.Zones.IsLane(new GridPos(t.X + dx, t.Y + dy)))));
        world.Zones.SetResidential(near, true);
        world.Zones.SetResidential(new GridPos(near.X - 1, near.Y), true);
        Household family = ANewFamily(world, "Croft");
        Assert.True(Household.TilesClippedOff(world, world.PlotFor(near, PlotShape.Quarters[2], family.Id)) >= 0, "The near pair would not take a house, so nothing is posed.");

        HomeSite chosen = Household.ChooseSite(world, site, family.Id);
        int yard = YardOf(world, chosen.Front, chosen.Facing, family.Id);
        _output.WriteLine($"near {near}, square at {centre}; chose {chosen.Front}, yard {yard}: {chosen.WhyHere}");
        Assert.True(yard >= Config.HomeSmallestYardTiles, $"The house at {chosen.Front} keeps {yard} tiles of yard.");
        Assert.DoesNotContain("no painted spot", chosen.WhyHere);

        int said = log.Entries.Count;
        world.MarkHome(family.Id, chosen);
        Assert.DoesNotContain(log.Entries.Skip(said), e => e.Message.Contains("Paint more land for houses", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐⭐ <b>A spot with a yard is taken wherever the paint has one, at any of the 64 turns — and where it has none the family still
    /// builds, and the log says to paint more land</b> (D1398). Forty ragged patches of paint; wherever the chooser finds
    /// no yard, every painted tile is asked by hand at every turn.
    /// </summary>
    [Fact]
    public void TheChooserFindsAYardWhereverThePaintHasOne()
    {
        var log = new InMemoryLogSink();
        (SimWorld world, GridPos centre) = ASquareWithAPath(_ => Array.Empty<GridPos>(), log: log);
        Household family = ANewFamily(world, "Croft");
        int withAYard = 0, without = 0, aLittle = 0, none = 0;
        for (int patch = 0; patch < 40; patch++)
        {
            Paint(world, centre, 8, painted: false);
            for (int i = 0; i < 25; i++)
            {
                // A ragged patch, two tiles in five of a 5×5, by hash so it is the same every run; the last ten have painted water in them,
                // which a glance at the paint counts as yard and the fence does not.
                var tile = new GridPos(centre.X + (i % 5) - 2, centre.Y + (i / 5) - 2);
                int ground = PlotShape.ByHash((patch * 25) + i, 77, patch < 30 ? new[] { 0, 0, 0, 1, 1 } : new[] { 0, 0, 0, 0, 1, 1, 1, 1, 1, 2 });
                world.Zones.SetResidential(tile, ground > 0);
                world.SetTerrain(tile, ground == 2 ? Terrain.Water : Terrain.Grass);
            }

            HomeSite site;
            try
            {
                site = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
            }
            catch (Household.NoRoomToBuildException)
            {
                Assert.False(AYardFitsSomewhere(world, family.Id), $"Patch {patch} has room for a house with a yard and none was sited.");
                none++;
                continue;
            }

            int yard = YardOf(world, site.Front, site.Facing, family.Id);
            Assert.True(yard >= Config.HomeSmallestYardTiles || !AYardFitsSomewhere(world, family.Id), $"Patch {patch} has a spot with a yard; the house at {site.Front} keeps {yard}.");
            Assert.Equal(yard < Config.HomeSmallestYardTiles, site.WhyHere.Contains("; no painted spot had room for a yard", StringComparison.Ordinal));
            withAYard += yard >= Config.HomeSmallestYardTiles ? 1 : 0;
            if (yard < Config.HomeSmallestYardTiles)
            {
                without++;
                aLittle += yard > 0 ? 1 : 0;
                int said = log.Entries.Count;
                world.MarkHome(family.Id, site);
                LogEntry told = Assert.Single(log.Entries.Skip(said), e => e.Message.Contains("Paint more land for houses", StringComparison.Ordinal));
                _output.WriteLine(told.Message);
                Assert.Contains(yard == 0 ? "is building without a yard" : $"is building with only {yard} tile of yard", told.Message);
                Assert.Equal(LogCategory.Warning, told.Category);
                world.CancelConstruction(world.HomeSiteFor(family.Id)!);
            }
        }

        _output.WriteLine($"{withAYard} patches with a yard, {without} houses without one ({aLittle} with a tile), {none} with no room for a house");
        Assert.True(withAYard > 10 && without > 3 && aLittle > 0, "The patches do not pose every case.");
    }

    /// <summary>
    /// ⛔ <b>No house reaches over a neighbour's yard, at any turn</b> (D1398, Joe's picture: the Crofts' corner lay 0.20 of a tile over
    /// the Groves' yard). Every tile round a neighbour at all 64 turns: a rectangle reaching into the neighbour's plot refuses the spot,
    /// though none of the new plot's own tiles are the neighbour's.
    /// </summary>
    [Fact]
    public void NoHouseReachesOverANeighboursYard()
    {
        (SimWorld world, GridPos centre) = ASquareWithAPath(_ => Array.Empty<GridPos>());
        Household neighbour = ANewFamily(world, "Grove");
        world.MarkHome(neighbour.Id, Household.ChooseSite(world, centre, neighbour.Id));
        Household family = ANewFamily(world, "Croft");
        int cornersOver = 0, taken = 0;
        for (int i = 0; i < 17 * 17; i++)
        {
            var front = new GridPos(centre.X + (i % 17) - 8, centre.Y + (i / 17) - 8);
            for (int k = 0; k < 64; k++)
            {
                Angle facing = Angle.FromTurnFraction(k, 64);
                PlotShape plot = world.PlotFor(front, facing, family.Id);
                bool over = world.HomeFootprintAt(front, facing).ReachedTiles().Any(t => world.Zones.PlotOwner(t) == neighbour.Id);
                cornersOver += over && plot.Tiles.All(t => world.Zones.PlotOwner(t) == 0) && plot.Lane.All(t => world.Zones.PlotOwner(t) == 0) ? 1 : 0;
                if (Household.TilesClippedOff(world, plot) >= 0)
                {
                    taken++;
                    Assert.False(over, $"A house at {front} turned {k}/64 reaches over the neighbour's yard.");
                }
            }
        }

        _output.WriteLine($"{cornersOver} spots reach over the yard with the drawn edge alone; {taken} can be taken");
        Assert.True(cornersOver > 0 && taken > 0, "Nothing was posed.");
    }

    /// <summary>
    /// With no path in reach, the first houses face the village — the paths start there (§9.5 P1).
    /// </summary>
    /// <remarks>
    /// Red with the no-path branch gone: the direction is empty and the house faces north whatever
    /// the village's bearing.
    /// </remarks>
    [Fact]
    public void AHouseWithNoPathNearFacesTheVillage()
    {
        (SimWorld world, GridPos centre) = ASquareWithAPath(_ => Array.Empty<GridPos>());
        GridPos village = DueWestOf(centre);
        HomeSite site = SiteFamilies(world, 1, village)[0];

        // ⚠️ The bearing itself, to the 1/64 turn, not "anywhere toward it": the first draft scored
        // ZERO against the no-path branch removed, because a house facing north passed whenever the
        // village lay anywhere north of the square.
        double bearing = System.Math.Atan2(village.X - site.Front.X, -(village.Y - site.Front.Y));
        int expected = (int)System.Math.Round(bearing / (2 * System.Math.PI) * 64) & 63;
        int got = site.Facing.Raw / 1024;
        int apart = System.Math.Min((got - expected) & 63, (expected - got) & 63);
        Assert.True(apart <= 1, $"The house at {site.Front} faces {got}/64, not the village at {village} ({expected}/64).");
        Assert.Contains("facing the village", site.WhyHere);
    }

    /// <summary>
    /// ⛔ The fence is what was built (D388): fixed the day the house is marked, a log a yard
    /// tile on the recipe, unmoved by the brush afterwards, and refunded with the house.
    /// </summary>
    /// <remarks>
    /// Joe: *"it feels too malleable."* A yard tile the paint had not reached on the marking day
    /// is outside the fence for good, even painted the day after; a yard tile fenced that day
    /// stays fenced when its paint goes. Red with the fence re-read from the paint: the
    /// painted-after tile joins the plot.
    /// </remarks>
    [Fact]
    public void TheFenceIsWhatWasBuilt()
    {
        SimWorld world = Bare();
        GridPos centre = ABareSquareAtLeast(world, world.Map.FoundingSite, 1, 3);
        Paint(world, centre, 3);

        Household family = ANewFamily(world, "Ashford");
        HomeSite site = Household.ChooseSite(world, world.Map.FoundingSite, family.Id);
        PlotShape plot = world.PlotFor(site.Front, site.Facing, family.Id);

        // One yard tile unpainted on the marking day.
        GridPos bare = plot.Tiles[plot.Tiles.Count - 1];
        Assert.DoesNotContain(bare, plot.House);
        world.Zones.SetResidential(bare, false);

        world.MarkHome(family.Id, site);
        List<GridPos> fenced = new(family.FencedTiles);
        _output.WriteLine($"fenced {fenced.Count} of {plot.Tiles.Count}: {string.Join(" ", fenced)}; bare {bare}");
        Assert.DoesNotContain(bare, fenced);
        Assert.Equal(plot.Tiles.Count - 1, fenced.Count);

        // The recipe carries the fence: a log a yard tile over the catalogue's house.
        Workplace siteOf = world.HomeSiteFor(family.Id)!;
        int houseLogs = 0;
        foreach (MaterialCost cost in BuildingRecipe.For(BuildingKind.Home, world.Config).Materials)
        {
            if (cost.Goods == Goods.Logs) { houseLogs = cost.Amount; }
        }

        int siteLogs = 0;
        foreach (MaterialCost cost in siteOf.Construction!.Recipe.Materials)
        {
            if (cost.Goods == Goods.Logs) { siteLogs = cost.Amount; }
        }

        int yardTiles = fenced.Count - plot.House.Count;
        Assert.Equal(houseLogs + (yardTiles * world.Config.FenceLogsPerTile), siteLogs);
        Assert.Contains($"{yardTiles} tiles of fence", siteOf.Construction.Name);

        // Painted the day after: still outside. Unpainted a fenced yard tile: still inside.
        world.Zones.SetResidential(bare, true);
        GridPos yard = fenced[fenced.Count - 1];
        Assert.DoesNotContain(yard, plot.House);
        world.EraseResidential(yard);
        Assert.Equal(fenced, family.FencedTiles);
        Assert.Equal(0, world.Zones.PlotOwner(bare));
        Assert.Equal(family.Id, world.Zones.PlotOwner(yard));
        Assert.NotNull(world.HomeSiteFor(family.Id));
        Assert.False(world.HomeSiteFor(family.Id)!.Construction!.Demolishing, "unpainting the yard marked the house for demolition");

        // And the fence is in the hash.
        ulong before = StateHash.Compute(world);
        family.FencedTiles.RemoveAt(family.FencedTiles.Count - 1);
        Assert.NotEqual(before, StateHash.Compute(world));
    }

    // -----------------------------------------------------------------
    //  P6, the well (D427, §9.12)
    // -----------------------------------------------------------------

    /// <summary>
    /// A painted square with a well posed at its far side from the village, and families sited into
    /// it — returning each door's walk to the well.
    /// </summary>
    private (SimWorld World, Well Well, List<int> Walks) FamiliesBesideAWell(SimConfig config, int families, int farSide = 6)
    {
        (SimWorld world, GridPos centre) = ASquareWithAPath(_ => Array.Empty<GridPos>(), config);

        // The far side: the chooser's own pull is to the paint's edge nearest the village, so a
        // well on the near side would agree with it and prove nothing (D423's lesson — pose the
        // case that tells right from wrong).
        GridPos founding = world.Map.FoundingSite;
        int sx = System.Math.Sign(centre.X - founding.X);
        int sy = System.Math.Sign(centre.Y - founding.Y);
        var wellAt = new GridPos(centre.X + (sx * farSide), centre.Y + (sy * farSide));
        var well = new Well { Position = Point.CentreOf(wellAt), Name = "well 1", Kind = BuildingKind.Well };
        world.Wells.Add(well);
        world.StandingChanged();

        var walks = new List<int>();
        foreach (HomeSite site in SiteFamilies(world, families))
        {
            int cost = world.TravelCost.Cost(site.Front, well.Tile);
            walks.Add(cost / TravelCostField.BaseTileCost);
        }

        return (world, well, walks);
    }

    /// <summary>
    /// ⭐⭐ Houses gather round the well the player places (§9.12c) — the doors of families sited
    /// into a square with a well past its middle are nearer it than at <c>home_well_weight</c> 0.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>Posed at 300, not at the shipped weight, and the reason is the finding.</b> A step
    /// toward a well that lies away from the village costs a tile of walk to work AND a tile to the
    /// granary, so below 200 the well cannot out-pull the two (measured on this pose: mean door to
    /// well 13.0 at 0, 16.5 at 50, 15.8 at 100, 11.1 at 200, 9.0 at 300). This guards the term; the
    /// shipped weight is Joe's, from §9.12's table.
    /// </remarks>
    [Fact]
    public void HousesGatherRoundAWell()
    {
        (_, _, List<int> weighed) = FamiliesBesideAWell(Config with { HomeWellWeight = 300 }, 8, farSide: 3);
        (_, _, List<int> ignored) = FamiliesBesideAWell(Config with { HomeWellWeight = 0 }, 8, farSide: 3);

        double near = weighed.Average();
        double far = ignored.Average();
        _output.WriteLine($"door to well at 300: {string.Join(", ", weighed)} (mean {near:0.0}); "
            + $"at 0: {string.Join(", ", ignored)} (mean {far:0.0})");
        // ⚠️ RE-POSED AT D604: a well keeps a ring of public ground (`NoYardIsFencedRoundAWell`), so the house that stood
        // hard against it (its door 1 tile off) is refused and the families after it site again — doors at 300 went
        // 23, 18, 17, 1, 5, 6, 12, 18 (mean 12.5) → 23, 18, 17, 8, 2, 18, 10, 13 (mean 13.6), against 15.9 with the well
        // ignored. The pull holds; the count is taken within eight tiles, a ring's slack (it was six: 3 against 0, now 1).
        // ⚠️ The mean bar now clears by 0.3 of a tile (13.6 + 2 against 15.9) — a knife edge, written down, not tuned.
        // ⚠️ A TILE AND A HALF, NOT TWO — the price of doors, measured and accepted (D625, Joe: "keep D388 as
        // it is ... record the house-siting and herd guards as measured costs"). Walks go through doors now
        // (`doors.md §4.4`) and the site chooser prices every plot by them; switching that one rule off
        // (`DoorsOnEverySide`) puts this guard back at its old bar, and neither siting rule of D622 moves it.
        // Measured: doors to the well 14.9 against 16.3 with it ignored; the pull holds, smaller.
        Assert.True(near + 1 <= far, $"the well drew the houses in by less than a tile ({near:0.0} against {far:0.0})");
        // ⚠️ AND ONE MORE WITHIN EIGHT, NOT TWO — the same measured price (D625): 1 against 0 (2 or more before doors).
        Assert.True(weighed.Count(w => w <= 8) >= ignored.Count(w => w <= 8) + 1,
            "no more houses within eight tiles of the well than with it ignored");
    }

    /// <summary>
    /// ⛔ <b>No yard is fenced round a well</b> (Joe, D604: <i>"homes built on top of a well - that shouldnt happens"</i>;
    /// §3.5). A well keeps a ring of public ground: no house's fenced yard takes a tile within one of it.
    /// </summary>
    /// <remarks>
    /// Found in his Year-62 village: two yards each wrapped a well on three sides, the well's own tile the only one left
    /// out — `FencedTilesFor` clipped what stood on a tile and nothing round it, so the fence ran down the well's sides and
    /// under it. Posed where houses crowd a well hardest (`HousesGatherRoundAWell`'s pose, eight families).
    /// </remarks>
    [Fact]
    public void NoYardIsFencedRoundAWell()
    {
        (SimWorld world, Well well, _) = FamiliesBesideAWell(Config with { HomeWellWeight = 300 }, 8, farSide: 3);

        var touching = new List<string>();
        int yards = 0;
        foreach (Household family in world.Households)
        {
            foreach (GridPos tile in family.FencedTiles)
            {
                yards++;
                if (Math.Abs(tile.X - well.Tile.X) <= 1 && Math.Abs(tile.Y - well.Tile.Y) <= 1)
                {
                    touching.Add($"household {family.Id} at {tile}");
                }
            }
        }

        _output.WriteLine($"{yards} fenced tiles; beside the well at {well.Tile}: {(touching.Count == 0 ? "none" : string.Join(", ", touching))}");
        Assert.True(yards > 0, "Nobody was fenced, so this measures nothing.");
        Assert.Empty(touching);
    }

    /// <summary>
    /// ⛔ <b>No yard is fenced under a building's drawn edge</b> (D1163, Joe's Willowdale note 3: the market's 2×2 at (0.89, 5.31)
    /// claims rows 4–5 by the centre rule and is drawn to 6.31, and the Frosts' fence, marked after it, ran a third of a tile
    /// under it). A market set off the grid by the same fractions in a painted square: every plot that would take a tile its
    /// rectangle reaches into, and not as the house's own, fences without it.
    /// </summary>
    [Fact]
    public void NoYardIsFencedUnderABuildingsDrawnEdge()
    {
        (SimWorld world, GridPos centre) = ASquareWithAPath(_ => Array.Empty<GridPos>());
        var at = new Point(Fixed.FromRatio((centre.X * 100) + 89, 100), Fixed.FromRatio((centre.Y * 100) + 31, 100));
        PlacementVerdict marked = world.Mark(BuildingKind.Market, at);
        Assert.True(marked.Allowed, marked.Reason);
        Footprint market = world.FootprintOf(BuildingKind.Market, at);
        List<GridPos> under = market.ReachedTiles().Except(market.CoveredTiles()).ToList();
        Assert.NotEmpty(under);
        Assert.All(under, t => Assert.True(world.ABuildingReachesInto(t), $"{t} is not reached"));
        Assert.False(world.ABuildingReachesInto(new GridPos(centre.X + 4, centre.Y + 4)));

        Household family = ANewFamily(world, "Frost");
        int asked = 0;
        for (int dy = -4; dy <= 4; dy++)
        {
            for (int dx = -4; dx <= 4; dx++)
            {
                for (int turn = 0; turn < 4; turn++)
                {
                    PlotShape plot = world.PlotFor(new GridPos(centre.X + dx, centre.Y + dy), Angle.FromRaw((ushort)(turn * 16384)), family.Id);
                    foreach (GridPos tile in under.Where(t => plot.Tiles.Contains(t) && !plot.House.Contains(t)))
                    {
                        asked++;
                        Assert.DoesNotContain(tile, world.FencedTilesFor(plot));
                    }
                }
            }
        }

        _output.WriteLine($"{under.Count} tiles under the market's edge: {string.Join(", ", under)}; {asked} plots asked of them");
        Assert.True(asked > 0, "No plot took a tile under the edge, so this measures nothing.");
    }

    /// <summary>
    /// ⛔ <b>And no building is placed with its wall over a yard</b> (D1163): a market set a fraction off the grid beside the founders'
    /// yards, its rectangle reaching into a yard tile its centre rule does not cover, is refused, saying why.
    /// </summary>
    [Fact]
    public void NoBuildingIsPlacedWithItsWallOverAYard()
    {
        SimWorld world = SimWorld.Create(Config);
        var yards = new HashSet<GridPos>(world.Households.SelectMany(h => h.FencedTiles));
        Assert.NotEmpty(yards);
        int overTheFence = 0;
        foreach (GridPos tile in yards.SelectMany(y => Enumerable.Range(-3, 7).SelectMany(dy => Enumerable.Range(-3, 7).Select(dx => new GridPos(y.X + dx, y.Y + dy)))).Distinct())
        {
            foreach ((int fx, int fy) in new[] { (30, 0), (-30, 0), (0, 30), (0, -30) })
            {
                Point centre = world.AnchorOn(BuildingKind.Market, tile);
                var at = new Point(centre.X + Fixed.FromRatio(fx, 100), centre.Y + Fixed.FromRatio(fy, 100));
                Footprint shape = world.FootprintOf(BuildingKind.Market, at);
                bool onAYard = shape.CoveredTiles().Any(yards.Contains);
                bool overAYard = shape.ReachedTiles().Any(yards.Contains);
                PlacementVerdict verdict = world.CanBuildAt(BuildingKind.Market, at);
                if (!onAYard && overAYard)
                {
                    Assert.False(verdict.Allowed, $"A market at {at} was allowed with its wall over a yard.");
                    overTheFence += verdict.Reason.StartsWith("Its wall would stand over", StringComparison.Ordinal) ? 1 : 0;
                }
            }
        }

        _output.WriteLine($"{overTheFence} placements refused for a wall over a fence");
        Assert.True(overTheFence > 0, "Nothing was refused for its wall over a yard.");
    }

    /// <summary>
    /// ⛔ <b>And no house stands beside a well</b> (D604): a plot that fits stops fitting when a well stands in its yard
    /// against the house. A house's own tiles are always inside its fence, so the yard's clip alone cannot keep the ring.
    /// </summary>
    /// <remarks>
    /// Asked of the plot directly, as the seam guard is: in <c>NoYardIsFencedRoundAWell</c>'s pose the chooser's score
    /// already steers houses off the ring, and a mutant dropping this check scored zero there (D604's W2).
    /// </remarks>
    [Fact]
    public void NoHouseStandsBesideAWell()
    {
        SimWorld world = Bare();
        GridPos centre = ABareSquareAtLeast(world, world.Map.FoundingSite, 1, 4);
        Paint(world, centre, 4);
        Household family = ANewFamily(world, "Ashford");
        Angle facing = Angle.FromDegrees(0);
        PlotShape plot = world.PlotFor(centre, facing, family.Id);
        Assert.True(Household.TilesClippedOff(world, plot) >= 0, "The plot does not fit before the well, so nothing is posed.");

        // A yard tile against the house — not the house, the door or the lane: a well there clips the yard, and only the
        // house's own check can refuse the plot.
        GridPos? beside = null;
        foreach (GridPos tile in plot.Tiles)
        {
            bool against = plot.House.Any(h => Math.Abs(h.X - tile.X) + Math.Abs(h.Y - tile.Y) == 1);
            if (against && !plot.House.Contains(tile) && tile != plot.Door && !plot.Lane.Contains(tile))
            {
                beside = tile;
                break;
            }
        }

        Assert.True(beside is not null, "The plot has no yard tile against its house.");
        world.Wells.Add(new Well { Position = Point.CentreOf(beside!.Value), Name = "well 1", Kind = BuildingKind.Well });
        world.StandingChanged();

        _output.WriteLine($"the house on {string.Join(" ", plot.House)}; a well at {beside}");
        Assert.Equal(-1, Household.TilesClippedOff(world, plot));
    }

    /// <summary>
    /// ⭐ The card says the well once the valley has one, and not before (§9.12c).
    /// </summary>
    [Fact]
    public void TheSentenceNamesTheWellOnlyWhenThereIsOne()
    {
        (SimWorld world, _, _) = FamiliesBesideAWell(Config, 4, farSide: 0);
        List<string> said = world.Households.Where(h => h.Id >= 900).Select(h => h.WhyHere).ToList();
        Assert.All(said, why => Assert.True(
            why.Contains(" to the well,", StringComparison.Ordinal) || why.EndsWith("; no well near.", StringComparison.Ordinal),
            $"no word of the well: {why}"));
        Assert.Contains(said, why => why.Contains(" to the well,", StringComparison.Ordinal));

        (SimWorld none, _) = ASquareWithAPath(_ => Array.Empty<GridPos>());
        foreach (HomeSite site in SiteFamilies(none, 2))
        {
            Assert.DoesNotContain("well", site.WhyHere, StringComparison.Ordinal);
        }
    }

}

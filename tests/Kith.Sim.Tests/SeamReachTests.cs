using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// A quarry or a mine stands within reach of its seam, and paints only the seam within that reach —
/// <c>specs/seam-reach.md</c> (D539, D540, D541; Joe: *"same way fishing hut is for water"*, *"4 tiles"*, then
/// *"update from 4 tiles distance to 2 tiles. i want it even closer."*).
/// </summary>
/// <remarks>
/// <para>
/// Every "is this site otherwise fine?" is asked of the same valley with the rule switched off
/// (<c>face_reach_tiles</c> 0), so a refusal here can only be the rule's.
/// </para>
/// </remarks>
public sealed class SeamReachTests
{
    private readonly ITestOutputHelper _output;

    public SeamReachTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Shipped => ShippedConfig.Load();

    /// <summary>The shipped reach. Every pose reads it; only the pin below states the number.</summary>
    private static int Reach => Shipped.RowOf(BuildingKind.Quarry).MustBeNear!.Tiles;

    /// <summary>
    /// The shipped valley with the quarry's and the mine's reach at <paramref name="tiles"/> — nought for none. The rows'
    /// since 7A (D1228), where <c>with { FaceReachTiles = … }</c> posed it before the file stated them.
    /// </summary>
    private static SimConfig ShippedWithReach(int tiles) => Shipped
        .WithBuilding(BuildingKind.Quarry, row => row with { MustBeNear = tiles > 0 ? row.MustBeNear! with { Tiles = tiles } : null })
        .WithBuilding(BuildingKind.Mine, row => row with { MustBeNear = tiles > 0 ? row.MustBeNear! with { Tiles = tiles } : null });

    /// <summary>
    /// ⚠️ THE RIVER POSES RUN AT A REACH OF 4 (D541). At the shipped 2 no site in this valley has dry ground across the
    /// water within reach — the river is wider than that — so "cut off" at 2 is a walled-in seam far more than a river.
    /// The rule does not read the number to decide reachability, so the river is posed where it can be.
    /// </summary>
    private const int RiverReach = 4;

    private static SimWorld AValley(SimConfig config) =>
        SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;

    // ---------------------------------------------------------------
    //  The rows
    // ---------------------------------------------------------------

    [Fact]
    public void AQuarryAndAMineMustStandWithinTwoTilesOfTheirSeam()
    {
        SimConfig shipped = Shipped;
        Assert.Equal(2, Reach);

        SimWorld world = AValley(shipped);
        foreach (BuildingKind kind in new[] { BuildingKind.Quarry, BuildingKind.Mine })
        {
            NearRule? rule = world.BuildingsCatalog[kind]!.MustBeNear;
            Assert.NotNull(rule);
            Assert.Equal(2, rule!.Tiles);

            // The row and the job cannot disagree about which seam it is.
            JobKind trade = world.BuildingsCatalog.EmployedBy(kind)!.Value;
            Assert.Equal(world.JobsCatalog.FaceOf(trade), rule.Terrain);
        }

        // Nothing else carries the rule: the fishery's touch and the lodge's woods decide theirs.
        foreach (BuildingKind kind in Enum.GetValues<BuildingKind>())
        {
            if (kind is not (BuildingKind.Quarry or BuildingKind.Mine) && world.BuildingsCatalog[kind] is BuildingRow row)
            {
                Assert.Null(row.MustBeNear);
            }
        }
    }

    // ---------------------------------------------------------------
    //  Placing
    // ---------------------------------------------------------------

    /// <summary>A quarry beside rock stands; the same quarry with no rock within reach is refused, in words.</summary>
    [Fact]
    public void AQuarryStandsNearRockAndNowhereElse()
    {
        TheBuildingStandsNearItsSeamAndNowhereElse(BuildingKind.Quarry, Terrain.Rock, "rock");
    }

    /// <summary>The same for a mine and iron — and stone beside it is not iron.</summary>
    [Fact]
    public void AMineStandsNearIronAndNowhereElse()
    {
        TheBuildingStandsNearItsSeamAndNowhereElse(BuildingKind.Mine, Terrain.IronDeposit, "iron");

        // Beside rock with no iron within reach: the face is the trade's, not any seam's.
        SimWorld off = AValley(ShippedWithReach(0));
        SimWorld on = AValley(Shipped);
        GridPos? site = FindASite(off, BuildingKind.Mine,
            at => SeamWithin(off, at, Terrain.Rock, Reach, reachable: true) && !SeamWithin(off, at, Terrain.IronDeposit, Reach, reachable: false));
        Assert.NotNull(site);
        PlacementVerdict verdict = on.CanBuildAt(BuildingKind.Mine, site!.Value);
        _output.WriteLine($"a mine beside rock with no iron near, at {site}: {verdict.Reason}");
        Assert.False(verdict.Allowed);
        Assert.Contains("iron", verdict.Reason, StringComparison.Ordinal);
    }

    /// <summary>⭐ Rock only across the river is not near — it is unreachable, and the sentence says so (D110).</summary>
    [Fact]
    public void RockAcrossTheRiverDoesNotCount()
    {
        SimWorld off = AValley(ShippedWithReach(0));
        SimWorld on = AValley(ShippedWithReach(RiverReach));

        // A site the rule-free valley allows, with no seam of any kind near it and dry ground across the water
        // within reach.
        GridPos? farBank;
        GridPos? site = FindASite(off, BuildingKind.Quarry, at =>
        {
            if (SeamWithin(off, at, Terrain.Rock, RiverReach, reachable: false))
            {
                return false;
            }

            return UnreachableDryGroundWithin(off, at, RiverReach) is not null;
        });
        Assert.NotNull(site);
        farBank = UnreachableDryGroundWithin(off, site!.Value, RiverReach);

        Assert.True(on.SetTerrain(farBank!.Value, Terrain.Rock), $"could not lay rock at {farBank}");
        Assert.False(on.TravelCost.CanReach(on.Map.FoundingSite, farBank.Value), "the posed rock is reachable after all");

        PlacementVerdict verdict = on.CanBuildAt(BuildingKind.Quarry, site!.Value);
        _output.WriteLine($"rock only across the water from {site} (at {farBank}): {verdict.Reason}");
        Assert.False(verdict.Allowed);
        Assert.Contains("across the water", verdict.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ THE REACH IS MEASURED FROM THE NEAREST TILE OF THE BUILDING (D701; Joe, 2026-11-07: <i>"why cant i build a quarry near
    /// this particular stone seam. it works for all other seams."</i>). A 2×1 quarry's anchor is its right-hand tile, so rock at
    /// the reach past its left end was one too far from the anchor and refused while the same rock on the right passed. Now rock
    /// at the reach from the left tile is allowed AND the claim sees it; one tile further is refused with how far off the
    /// nearest is; a corner of the grown box is refused by the diamond's distance; and a ghost turned a quarter reads the reach
    /// from its own far end.
    /// </summary>
    [Fact]
    public void TheReachIsMeasuredFromTheNearestTileOfTheBuilding()
    {
        SimWorld off = AValley(ShippedWithReach(0));
        SimWorld on = AValley(Shipped);
        GridPos? found = FindASite(off, BuildingKind.Quarry, at => AllOpenGrassAround(off, at, Reach + 5));
        Assert.NotNull(found);
        GridPos site = found!.Value;

        List<GridPos> footprint = on.FootprintOf(BuildingKind.Quarry, on.AnchorOn(BuildingKind.Quarry, site)).CoveredTiles();
        Assert.Equal(2, footprint.Count);
        int left = footprint.Min(t => t.X);
        Assert.Equal(site.X - 1, left);

        // The reach past the left end: Reach from the building, Reach + 1 from its anchor. Allowed, and the claim sees the seam.
        var within = new GridPos(left - Reach, site.Y);
        Assert.True(on.SetTerrain(within, Terrain.Rock));
        PlacementVerdict allowed = on.CanBuildAt(BuildingKind.Quarry, site);
        Assert.True(allowed.Allowed, allowed.Reason);
        Assert.Contains(within, on.SeamToClaim(BuildingKind.Quarry, site));
        Assert.True(on.SetTerrain(within, Terrain.Grass));

        // One tile further: refused, and the sentence says how far off the nearest is.
        var beyond = new GridPos(left - Reach - 1, site.Y);
        Assert.True(on.SetTerrain(beyond, Terrain.Rock));
        PlacementVerdict refused = on.CanBuildAt(BuildingKind.Quarry, site);
        _output.WriteLine($"rock {Reach + 1} past the left end of a quarry at {site}: {refused.Reason}");
        Assert.False(refused.Allowed);
        Assert.Contains($"none within {Reach} tiles", refused.Reason, StringComparison.Ordinal);
        Assert.Contains($"the nearest is {Reach + 1} tiles off", refused.Reason, StringComparison.Ordinal);
        Assert.Empty(on.SeamToClaim(BuildingKind.Quarry, site));
        Assert.True(on.SetTerrain(beyond, Terrain.Grass));

        // A corner of the grown box: Reach across and Reach up is 2 × Reach by the diamond, not Reach.
        var corner = new GridPos(left - Reach, site.Y - Reach);
        Assert.True(on.SetTerrain(corner, Terrain.Rock));
        refused = on.CanBuildAt(BuildingKind.Quarry, site);
        Assert.False(refused.Allowed, "a corner of the grown box passed as within reach");
        Assert.Contains($"the nearest is {2 * Reach} tiles off", refused.Reason, StringComparison.Ordinal);
        Assert.True(on.SetTerrain(corner, Terrain.Grass));

        // Turned a quarter: the reach is read from whatever tiles the turned footprint covers (a half-tile anchor joins six),
        // so rock at the reach above its topmost row is allowed — the far end, not the anchor, decides.
        Angle turned = Angle.FromTurnFraction(1, 4);
        Point anchor = on.AnchorOn(BuildingKind.Quarry, site);
        List<GridPos> tall = on.FootprintOf(BuildingKind.Quarry, anchor, turned).CoveredTiles();
        int top = tall.Min(t => t.Y);
        Assert.True(top < site.Y, "the turned footprint should reach a row above the anchor's");
        var above = new GridPos(tall.Min(t => t.X), top - Reach);
        Assert.True(Distance(above, site) > Reach, "the pose must put the rock out of the anchor's own reach");
        Assert.True(on.SetTerrain(above, Terrain.Rock));
        PlacementVerdict turnedOk = on.CanBuildAt(BuildingKind.Quarry, anchor, facing: turned);
        Assert.True(turnedOk.Allowed, turnedOk.Reason);
        Assert.True(on.SetTerrain(above, Terrain.Grass));
    }

    /// <summary>Every tile within <paramref name="radius"/> (a square) is grass the village can walk to.</summary>
    private static bool AllOpenGrassAround(SimWorld world, GridPos centre, int radius)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var at = new GridPos(centre.X + dx, centre.Y + dy);
                if (!world.Map.Contains(at) || world.Map.TerrainAt(at) != Terrain.Grass
                    || !world.TravelCost.CanReach(world.Map.FoundingSite, at))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // ---------------------------------------------------------------
    //  Painting
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A QUARRY WORKS THE WHOLE SEAM IT STANDS BY (D561, Joe: <i>"the volume of give-able ground for iron and stone nodes
    /// ... doesn't seem to line up very well with the map and the stone one is very small"</i>). It stands within reach of its
    /// rock (D541) and paints any of the rock joined to that — and none of a seam it does not stand by. D540's Q2 answer
    /// (no painting the big seam across the valley) holds: a separate seam is still refused, in words.
    /// </summary>
    [Fact]
    public void AQuarryPaintsTheWholeSeamItStandsBy()
    {
        (SimWorld world, Workplace quarry, GridPos near) = AQuarryByItsRock();
        GridPos at = quarry.Position.ToTile();
        Assert.True(world.CanPaintWorkGround(quarry, near).Allowed, $"rock {Distance(at, near)} tiles away was refused");

        // The seam runs on, well past the reach: all of it is the quarry's to work.
        List<GridPos> line = LayALine(world, at, near, Reach + 3, _ => Terrain.Rock);
        GridPos far = line[^1];
        Assert.True(Distance(at, far) > Reach, $"the far end is only {Distance(at, far)} tiles away");
        PlacementVerdict joined = world.CanPaintWorkGround(quarry, far);
        Assert.True(joined.Allowed, $"rock {Distance(at, far)} tiles away on the quarry's own seam was refused: {joined.Reason}");

        // A seam of its own, past the reach, is not this quarry's.
        GridPos lone = ALoneTile(world, at, line);
        world.SetTerrain(lone, Terrain.Rock);
        PlacementVerdict refused = world.CanPaintWorkGround(quarry, lone);
        _output.WriteLine($"rock {Distance(at, far)} tiles away on its seam: allowed; a lone rock {Distance(at, lone)} away: {refused.Reason}");
        Assert.False(refused.Allowed);
        Assert.Contains("Not the seam", refused.Reason, StringComparison.Ordinal);
    }

    /// <summary>Rock and iron are two seams even where they touch: a quarry does not reach through iron to the rock beyond it.</summary>
    [Fact]
    public void AQuarryDoesNotReachThroughIronToTheRockBeyond()
    {
        (SimWorld world, Workplace quarry, GridPos near) = AQuarryByItsRock();
        GridPos at = quarry.Position.ToTile();
        List<GridPos> line = LayALine(world, at, near, Reach + 5, k => k == 3 ? Terrain.IronDeposit : Terrain.Rock);
        GridPos beforeTheIron = line[1];
        GridPos far = line[^1];

        Assert.True(world.CanPaintWorkGround(quarry, beforeTheIron).Allowed, "the rock before the iron is the quarry's own seam");
        PlacementVerdict refused = world.CanPaintWorkGround(quarry, far);
        Assert.False(refused.Allowed, "the quarry reached through iron to the rock beyond it");
        Assert.Contains("Not the seam", refused.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    /// The seams are an index kept on the ground's own counter (CLAUDE.md: nothing derivable rebuilt per ask) — so clearing
    /// the one tile that joins two halves makes them two seams at the next ask, and the far half is no longer the quarry's.
    /// </summary>
    [Fact]
    public void ASeamClearedInTwoIsTwoSeams()
    {
        (SimWorld world, Workplace quarry, GridPos near) = AQuarryByItsRock();
        GridPos at = quarry.Position.ToTile();
        List<GridPos> line = LayALine(world, at, near, Reach + 4, _ => Terrain.Rock);
        GridPos far = line[^1];
        Assert.True(world.CanPaintWorkGround(quarry, far).Allowed, "the far end of the quarry's own seam was refused");

        world.SetTerrain(line[2], Terrain.Grass);
        Assert.False(world.CanPaintWorkGround(quarry, far).Allowed, "the far half is still the quarry's after the seam was cleared in two");
    }

    /// <summary>
    /// An outcrop is one seam however its tiles touch — corner to corner too, because that is how a blob of rock is drawn and
    /// read. A run whose second tile steps aside diagonally is still the quarry's seam to its far end.
    /// </summary>
    [Fact]
    public void ASeamJoinedCornerToCornerIsOneSeam()
    {
        (SimWorld world, Workplace quarry, GridPos near) = AQuarryByItsRock();
        GridPos at = quarry.Position.ToTile();
        List<GridPos> line = LayALine(world, at, near, Reach + 4, _ => Terrain.Rock);

        // The first tile of the run moved one step aside: it now touches `near` and the run's second tile only at corners.
        GridPos first = line[0];
        var step = new GridPos(first.X - near.X, first.Y - near.Y);
        var aside = new GridPos(first.X + step.Y, first.Y + step.X);
        world.SetTerrain(first, Terrain.Grass);
        world.SetTerrain(aside, Terrain.Rock);

        PlacementVerdict verdict = world.CanPaintWorkGround(quarry, line[^1]);
        Assert.True(verdict.Allowed, $"a run joined corner to corner at {aside} was not one seam: {verdict.Reason}");
    }

    /// <summary>A quarry raised beside the nearest rock it may stand by, and that rock.</summary>
    private static (SimWorld World, Workplace Quarry, GridPos Near) AQuarryByItsRock()
    {
        SimWorld world = AValley(Shipped);
        GridPos? site = FindASite(world, BuildingKind.Quarry, at => SeamWithin(world, at, Terrain.Rock, Reach, reachable: true));
        Assert.NotNull(site);
        Workplace quarry = RaiseAQuarryAt(world, site!.Value);
        GridPos near = TheNearestReachable(world, Terrain.Rock, quarry.Position.ToTile());
        Assert.True(Distance(quarry.Position.ToTile(), near) <= Reach, "the quarry stands out of reach of its rock");
        return (world, quarry, near);
    }

    /// <summary>
    /// A straight run of seam leading away from <paramref name="near"/>, one tile per step, each step a tile further from
    /// the building — laid with a cleared corridor round it (grass beside and past the end) so no rock of the valley's own
    /// joins it but through <paramref name="near"/>. Step k's terrain is <paramref name="kind"/>(k), from 1.
    /// </summary>
    private static List<GridPos> LayALine(SimWorld world, GridPos building, GridPos near, int length, Func<int, Terrain> kind)
    {
        foreach (GridPos step in new[] { new GridPos(1, 0), new GridPos(-1, 0), new GridPos(0, 1), new GridPos(0, -1) })
        {
            var side = new GridPos(step.Y, step.X);
            var box = new List<GridPos>();
            bool fits = true;
            for (int k = 1; k <= length + 1 && fits; k++)
            {
                var on = new GridPos(near.X + (step.X * k), near.Y + (step.Y * k));
                fits = Distance(building, on) == Distance(building, near) + k;
                for (int p = -1; p <= 1 && fits; p++)
                {
                    var tile = new GridPos(on.X + (side.X * p), on.Y + (side.Y * p));
                    fits = world.Map.Contains(tile) && world.Map.TerrainAt(tile) != Terrain.Water && !world.StandsOn(tile);
                    box.Add(tile);
                }
            }

            if (!fits)
            {
                continue;
            }

            foreach (GridPos tile in box)
            {
                world.SetTerrain(tile, Terrain.Grass);
            }

            var line = new List<GridPos>();
            for (int k = 1; k <= length; k++)
            {
                var on = new GridPos(near.X + (step.X * k), near.Y + (step.Y * k));
                world.SetTerrain(on, kind(k));
                line.Add(on);
            }

            Assert.All(line, t => Assert.True(world.TravelCost.CanReach(world.Map.FoundingSite, t), $"{t} cannot be walked to"));
            return line;
        }

        Assert.Fail($"No straight run of {length} tiles leads away from {near} on dry, open ground.");
        return null!;
    }

    /// <summary>A reachable tile past the reach whose every neighbour is no seam and nowhere near the laid line.</summary>
    private static GridPos ALoneTile(SimWorld world, GridPos building, IReadOnlyList<GridPos> line)
    {
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            GridPos at = world.Zones.PositionOf(i);
            int d = Distance(building, at);
            if (d <= Reach + 2 || d > Reach + 12 || world.Map.TerrainAt(at) != Terrain.Grass || world.StandsOn(at)
                || line.Any(t => Math.Abs(t.X - at.X) <= 2 && Math.Abs(t.Y - at.Y) <= 2)
                || !world.TravelCost.CanReach(world.Map.FoundingSite, at))
            {
                continue;
            }

            bool alone = true;
            for (int dy = -1; dy <= 1 && alone; dy++)
            {
                for (int dx = -1; dx <= 1 && alone; dx++)
                {
                    var n = new GridPos(at.X + dx, at.Y + dy);
                    alone = !world.Map.Contains(n) || !TerrainRules.IsSeam(world.Map.TerrainAt(n));
                }
            }

            if (alone)
            {
                return at;
            }
        }

        Assert.Fail("No lone grass tile past the reach.");
        return default;
    }

    /// <summary>Rock within reach but across the water is no face for this quarry.</summary>
    /// <remarks>
    /// Posed, never found: a site beside the river with dry ground across it within reach, a tile of rock laid on the
    /// near bank so a quarry may stand there, and a tile laid on the far bank to paint.
    /// </remarks>
    [Fact]
    public void AQuarryPaintsNoRockAcrossTheWater()
    {
        SimWorld off = AValley(ShippedWithReach(0));
        SimWorld world = AValley(ShippedWithReach(RiverReach));
        GridPos? farBank;
        GridPos? nearBank;
        GridPos? site = FindASite(off, BuildingKind.Quarry, at =>
        {
            return UnreachableDryGroundWithin(off, at, RiverReach) is not null && ReachableGrassWithin(off, at, RiverReach) is not null;
        });
        Assert.NotNull(site);
        farBank = UnreachableDryGroundWithin(off, site!.Value, RiverReach);
        nearBank = ReachableGrassWithin(off, site.Value, RiverReach);

        Assert.True(world.SetTerrain(nearBank!.Value, Terrain.Rock));
        Assert.True(world.SetTerrain(farBank!.Value, Terrain.Rock));
        Workplace quarry = RaiseAQuarryAt(world, site!.Value);

        PlacementVerdict near = world.CanPaintWorkGround(quarry, nearBank.Value);
        PlacementVerdict across = world.CanPaintWorkGround(quarry, farBank.Value);
        _output.WriteLine($"quarry at {site}: rock on its bank — {(near.Allowed ? "allowed" : near.Reason)}; across the water — {across.Reason}");
        Assert.True(near.Allowed, near.Reason);
        Assert.False(across.Allowed);
        Assert.Contains("across the water", across.Reason, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  Poses
    // ---------------------------------------------------------------

    private void TheBuildingStandsNearItsSeamAndNowhereElse(BuildingKind kind, Terrain face, string word)
    {
        SimWorld off = AValley(ShippedWithReach(0));
        SimWorld on = AValley(Shipped);

        GridPos? near = FindASite(off, kind, at => SeamWithin(off, at, face, Reach, reachable: true));
        Assert.NotNull(near);
        Assert.True(on.CanBuildAt(kind, near!.Value).Allowed, $"a {kind} with {face} within reach was refused");

        GridPos? far = FindASite(off, kind, at => !SeamWithin(off, at, face, Reach, reachable: false));
        Assert.NotNull(far);
        PlacementVerdict verdict = on.CanBuildAt(kind, far!.Value);
        _output.WriteLine($"a {kind} at {far} with no {face} within reach: {verdict.Reason}");
        Assert.False(verdict.Allowed);
        Assert.Contains(word, verdict.Reason, StringComparison.Ordinal);
        Assert.Contains($"{Reach} tiles", verdict.Reason, StringComparison.Ordinal);
    }

    /// <summary>The nearest tile to the founding, by travel, where the rule-free world lets this building stand and the test holds.</summary>
    private static GridPos? FindASite(SimWorld world, BuildingKind kind, Func<GridPos, bool> test)
    {
        GridPos from = world.Map.FoundingSite;
        GridPos? best = null;
        int cheapest = int.MaxValue;
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            GridPos at = world.Zones.PositionOf(i);
            int cost = world.TravelCost.Cost(at, from);
            if (cost == TravelCostField.Unreachable || cost >= cheapest || !test(at) || !world.CanBuildAt(kind, at).Allowed)
            {
                continue;
            }

            cheapest = cost;
            best = at;
        }

        return best;
    }

    private static bool SeamWithin(SimWorld world, GridPos centre, Terrain face, int reach, bool reachable)
    {
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(centre.X + dx, centre.Y + dy);
                if (world.Map.Contains(at) && world.Map.TerrainAt(at) == face
                    && (!reachable || world.TravelCost.CanReach(world.Map.FoundingSite, at)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static GridPos? UnreachableDryGroundWithin(SimWorld world, GridPos centre, int reach)
    {
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(centre.X + dx, centre.Y + dy);
                if (world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Grass
                    && !world.TravelCost.CanReach(world.Map.FoundingSite, at))
                {
                    return at;
                }
            }
        }

        return null;
    }

    private static GridPos TheNearestReachable(SimWorld world, Terrain terrain, GridPos from)
    {
        GridPos? best = null;
        int nearest = int.MaxValue;
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            GridPos at = world.Zones.PositionOf(i);
            if (world.Map.Tiles[i] == terrain && world.TravelCost.CanReach(world.Map.FoundingSite, at) && Distance(from, at) < nearest)
            {
                nearest = Distance(from, at);
                best = at;
            }
        }

        Assert.NotNull(best);
        return best!.Value;
    }

    private static int Distance(GridPos a, GridPos b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private static GridPos? ReachableGrassWithin(SimWorld world, GridPos centre, int reach)
    {
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                var at = new GridPos(centre.X + dx, centre.Y + dy);
                if ((dx != 0 || dy != 0) && world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Grass
                    && world.TravelCost.CanReach(world.Map.FoundingSite, at))
                {
                    return at;
                }
            }
        }

        return null;
    }

    /// <summary>A finished quarry here — the village lent the stone it takes to learn.</summary>
    private static Workplace RaiseAQuarryAt(SimWorld world, GridPos site)
    {
        world.StoneEverDug = Math.Max(world.StoneEverDug, world.Config.QuarryUnlockStone);
        PlacementVerdict marked = world.Mark(BuildingKind.Quarry, site);
        Assert.True(marked.Allowed, $"no quarry at {site}: {marked.Reason}");
        Workplace plan = world.Workplaces.Single(w => w.Construction?.Kind == BuildingKind.Quarry);
        BuildFixtures.StockTheSite(plan);
        for (int i = 0; i <= plan.Construction!.Recipe.WorkTicks; i++)
        {
            plan.Construction.Work();
        }

        world.Complete(plan);
        world.StoneEverDug = 0;
        return world.Workplaces.Single(w => w.Kind == JobKind.Quarrier && !w.IsSite);
    }
}

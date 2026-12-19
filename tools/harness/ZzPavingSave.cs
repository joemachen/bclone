using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1026's PLAY-SAVE MAKER — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any
// commit (D420). Makes Joe a labelled save to play paving on (`specs/paving.md §9`): his village from ZZ_SRC (a COPY of a save
// with a quarry standing and a master builder living — `hollowmere-honey-harrow-82`), with two stretches shown him the game's own
// way, so every stand-in is on the map when he loads: one stretch of COBBLE on the busiest packed lane, staked with the brush,
// gathered, its stone delivered and its work done, completed; one stretch of GRAVEL on the next, staked and gathered, its stone
// delivered and half its work done — half laid, half still pegged, its site in the queue for the village's builders to finish.
// The rest of the worn paths are left for him to stake. Then it proves the save on the build: the gravel stretch finished by the
// village's own builders, and what a walk down the cobbles costs against before.
//
// ZZ_SRC=<copy>.save ZZ_DST=<saves>/<label>/<label>.save
//   dotnet test tests/Kith.Sim.Tests -c Release --filter ZzPavingSave --logger "console;verbosity=detailed"
public sealed class ZzPavingSave
{
    private readonly ITestOutputHelper _o;

    public ZzPavingSave(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Make()
    {
        string? src = Environment.GetEnvironmentVariable("ZZ_SRC"), dst = Environment.GetEnvironmentVariable("ZZ_DST");
        if (src is null || dst is null) { return; }
        SimConfig config = ShippedConfig.Load();

        (SaveOpened opened, SimLoop loop) = Open(src, config);
        SimWorld w = loop.World;
        Assert.True(w.GravelKnown, "no quarry stands in the source village");
        Assert.True(w.CobbleKnown, "setting cobbles is not known in the source village (D1211: a technique, no longer a master builder)");
        _o.WriteLine($"ZZV source {w.Name} {w.Clock}: {w.Population} people, {w.InStores(Goods.Stone)} stone, paths {w.Paths.PathTiles}");

        var taken = new HashSet<GridPos>();
        List<GridPos> cobbles = AStretch(w, PathWear.Cobble, taken);
        Workplace cobbleSite = StakeAndGather(w, cobbles, BuildingKind.CobbledRoad);
        Deliver(cobbleSite);
        while (!cobbleSite.Construction!.IsFinished) { cobbleSite.Construction.Work(); }
        w.Complete(cobbleSite);
        Assert.All(cobbles, t => Assert.Equal(PathWear.Cobble, w.Paths.PavedAt(t)));
        _o.WriteLine($"ZZV cobbled {cobbles.Count} tiles: {string.Join(" ", cobbles)}");

        List<GridPos> gravel = AStretch(w, PathWear.Gravel, taken);
        Workplace gravelSite = StakeAndGather(w, gravel, BuildingKind.GravelRoad);
        Deliver(gravelSite);
        int half = gravelSite.Construction!.Recipe.WorkTicks / 2;
        for (int i = 0; i < half; i++) { gravelSite.Construction.Work(); }
        w.LayWhatIsWorked(gravelSite);
        int laid = gravel.Count(t => w.Paths.PavedAt(t) == PathWear.Gravel);
        _o.WriteLine($"ZZV gravel {gravel.Count} tiles, {laid} laid, its site {gravelSite.Name} at {gravelSite.Tile}: {string.Join(" ", gravel)}");

        Write(opened, loop, dst);
        Prove(dst, config, cobbles, gravel);
    }

    /// <summary>
    /// The busiest packed lane the brush would take that is not taken yet: from its most-worn tile, breadth-first over packed
    /// tiles the brush takes, up to the stretch's cap.
    /// </summary>
    private static List<GridPos> AStretch(SimWorld w, byte grade, HashSet<GridPos> taken)
    {
        var seeds = new List<(int Wear, GridPos At)>();
        for (int i = 0; i < w.Paths.Tiles.Count; i++)
        {
            GridPos t = w.Paths.PositionOf(i);
            if (w.Paths.PriceClassAt(i) == 2 && !taken.Contains(t) && w.WhyNotPaved(t, grade) is null)
            {
                seeds.Add((w.Paths.Tiles[i], t));
            }
        }

        // The busiest tile whose lane runs the stretch's full length — the most-worn tiles are often a doorstep, a lane of two.
        List<GridPos> best = new();
        foreach ((int _, GridPos seed) in seeds.OrderByDescending(s => s.Wear).ThenBy(s => s.At.Y).ThenBy(s => s.At.X))
        {
            List<GridPos> lane = LaneFrom(w, seed, grade, taken);
            if (lane.Count > best.Count) { best = lane; }
            if (best.Count == w.Config.PavingTilesPerSite) { break; }
        }

        Assert.NotEmpty(best);
        taken.UnionWith(best);
        return best;
    }

    private static List<GridPos> LaneFrom(SimWorld w, GridPos seed, byte grade, HashSet<GridPos> taken)
    {
        var stretch = new List<GridPos> { seed };
        var seen = new HashSet<GridPos> { seed };
        for (int head = 0; head < stretch.Count && stretch.Count < w.Config.PavingTilesPerSite; head++)
        {
            foreach ((int dx, int dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1) })
            {
                var n = new GridPos(stretch[head].X + dx, stretch[head].Y + dy);
                if (stretch.Count < w.Config.PavingTilesPerSite && !taken.Contains(n) && seen.Add(n) && w.Map.Contains(n)
                    && w.Paths.ClassAt(n) == 2 && w.WhyNotPaved(n, grade) is null)
                {
                    stretch.Add(n);
                }
            }
        }

        return stretch;
    }

    private static Workplace StakeAndGather(SimWorld w, List<GridPos> tiles, BuildingKind road)
    {
        foreach (GridPos t in tiles)
        {
            PlacementVerdict staked = w.PaintPaving(t, road);
            Assert.True(staked.Allowed, $"{t}: {staked.Reason}");
        }

        w.TendThePaving();
        return w.PavingSiteOver(tiles[0]) ?? throw new InvalidOperationException("no site gathered the stakes");
    }

    private static void Deliver(Workplace site)
    {
        foreach (MaterialCost owed in site.Construction!.Recipe.Materials) { site.Construction.Deliver(owed.Goods, owed.Amount); }
    }

    private static (SaveOpened, SimLoop) Open(string path, SimConfig config)
    {
        SaveOpened opened = SaveFile.Open(path, config);
        return (opened, opened.Loop ?? throw new InvalidOperationException($"refused: {opened.Refusal} / {opened.Detail}"));
    }

    private void Write(SaveOpened opened, SimLoop loop, string path)
    {
        var doc = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture), opened.Header.ShareCode);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        SaveFile.Write(path, doc);
        _o.WriteLine($"ZZV wrote {path}: {loop.World.Name} {loop.World.Clock}");
    }

    private void Prove(string path, SimConfig config, List<GridPos> cobbles, List<GridPos> gravel)
    {
        (_, SimLoop loop) = Open(path, config);
        SimWorld b = loop.World;
        _o.WriteLine($"ZZV the cobbles cost {string.Join(" ", cobbles.Select(b.TravelCost.CostToEnter))} to enter; packed earth costs {config.PathPackedTileCost}");
        _o.WriteLine($"ZZV opened: {b.Paths.PavedTiles} laid, {b.Paths.StakedTiles} staked, {b.BuildQueue().Count} in the queue "
            + $"(the gravel stretch {b.QueuePositionOf(b.PavingSiteOver(gravel[^1])!)} of them)");
        int dead0 = b.Villagers.Count(v => !v.Alive), days = 0;
        while (b.Paths.StakedTiles > 0 && days < config.DaysPerSeason * 8)
        {
            loop.Step(config.TicksPerDay);
            days++;
        }

        _o.WriteLine($"ZZV {(b.Paths.StakedTiles == 0 ? $"the gravel finished by the village {b.Clock}, {days} days on" : $"still staked after {days} days")}; "
            + $"laid {b.Paths.PavedTiles}; dead since the load {b.Villagers.Count(v => !v.Alive) - dead0}");
    }
}

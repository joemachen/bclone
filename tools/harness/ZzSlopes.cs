using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1166's MEASUREMENT — Joe's Willowdale note 11, call C1 B: `slope_steep_cost_percent` 150 → about 250, "measured over seeds
// first". Kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any commit (D420).
// The arm is the config key itself (`ZZ_STEEP`, default both 150 and 250 in one build), so no second worktree is needed.
//
// 1. Routes, at the founding (no wear yet, so the slope is the whole of the difference):
//      dotnet test tests/Kith.Sim.Tests -c Release --filter "FullyQualifiedName~ZzSlopes.Routes" --logger "console;verbosity=detailed"
//    Per setting (shipped / Hilly), seeds 1–40, from the founding centre to 150 seeded tiles and to the edge the carter and the bands
//    come in by: one ZZR line an arm — routes, steep tiles crossed, tiles walked, the walk's ticks, and how many routes changed shape.
//
// 2. The fifty-year village, unattended on `ShippedConfig.Established()`:
//      [ZZ_YEARS=50] [ZZ_SEEDS=30] dotnet test ... --filter "FullyQualifiedName~ZzSlopes.Villages"
//    One ZZS line an arm: dead valleys, alive, peak, starved, cold, the villagers' walking share.
//
// 3. His save, a COPY (`ZZ_SAVE=<file>`): the routes as in 1 from his founding, and ten more years walked (`ZZ_YEARS`), each arm.
public sealed class ZzSlopes
{
    private readonly ITestOutputHelper _o;

    public ZzSlopes(ITestOutputHelper o) => _o = o;

    private static int Env(string key, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(key), out int y) ? y : fallback;

    private static readonly int[] Arms = { 150, 250 };

    public static IEnumerable<object[]> Settings() => new[]
    {
        new object[] { "shipped", 0 },
        new object[] { "hilly", 200 },
    };

    [Theory]
    [MemberData(nameof(Settings))]
    public void Routes(string name, int hills)
    {
        int seeds = Env("ZZ_SEEDS", 40);
        var per = new Dictionary<int, List<GridPos>[]>();
        foreach (int arm in Arms)
        {
            var routes = new List<GridPos>[seeds * 151];
            var steep = new long[seeds];
            var tiles = new long[seeds];
            var ticks = new long[seeds];
            var edge = new long[seeds];
            Parallel.For(0, seeds, i =>
            {
                SimConfig config = ShippedConfig.Established() with { Seed = (ulong)(i + 1), SlopeSteepCostPercent = arm };
                if (hills > 0)
                {
                    config = config with { HillScalePercent = hills };
                }

                SimWorld world = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World;
                (steep[i], tiles[i], ticks[i], edge[i]) = Measure(world, routes, i * 151);
            });

            per[arm] = routes;
            int n = per[arm].Count(r => r is not null);
            _o.WriteLine($"ZZR {name} steep {arm}%: {n} routes, steep tiles crossed {steep.Sum()} ({steep.Sum() * 1000 / Math.Max(1, tiles.Sum()) / 10.0:F1}% of {tiles.Sum()} walked), "
                + $"ticks {ticks.Sum()}, the edge road {edge.Sum()} ticks over {seeds} valleys");
        }

        int changed = 0;
        int both = 0;
        for (int r = 0; r < per[150].Length; r++)
        {
            if (per[150][r] is { } a && per[250][r] is { } b)
            {
                both++;
                changed += a.SequenceEqual(b) ? 0 : 1;
            }
        }

        _o.WriteLine($"ZZR {name}: {changed} of {both} routes take another way at 250%");
    }

    [Fact]
    public void Villages()
    {
        int years = Env("ZZ_YEARS", 50);
        int seeds = Env("ZZ_SEEDS", 30);
        foreach (int arm in Arms)
        {
            var results = new (bool Dead, int Alive, int Peak, int Starved, int Cold, long Walking, long Living)[seeds];
            Parallel.For(0, seeds, i =>
            {
                SimConfig config = ShippedConfig.Established() with { Seed = (ulong)(i + 1), SlopeSteepCostPercent = arm };
                SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
                results[i] = Play(loop, years);
            });

            _o.WriteLine($"ZZS steep {arm}% y{years}: dead {results.Count(r => r.Dead)} of {seeds}, alive {results.Sum(r => r.Alive)}, "
                + $"peak {results.Sum(r => r.Peak)}, starved {results.Sum(r => r.Starved)}, cold {results.Sum(r => r.Cold)}, "
                + $"walking {results.Sum(r => r.Walking) * 1000 / Math.Max(1, results.Sum(r => r.Living)) / 10.0:F1}%");
        }
    }

    [Fact]
    public void OnHisSave()
    {
        string path = Environment.GetEnvironmentVariable("ZZ_SAVE")!;
        int years = Env("ZZ_YEARS", 10);
        var per = new Dictionary<int, List<GridPos>[]>();
        foreach (int arm in Arms)
        {
            SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load() with { SlopeSteepCostPercent = arm }, new InMemoryLogSink());
            Assert.True(opened.Loop is not null, opened.Detail);
            SimWorld world = opened.Loop!.World;
            var routes = new List<GridPos>[151];
            (long steep, long tiles, long ticks, long edge) = Measure(world, routes, 0);
            per[arm] = routes;
            var played = Play(opened.Loop, years);
            _o.WriteLine($"ZZH steep {arm}% (config reads {world.Config.SlopeSteepCostPercent}): steep crossed {steep} of {tiles} walked, ticks {ticks}, "
                + $"the edge road {edge} ticks; {years} years on: alive {played.Alive}, starved {played.Starved}, cold {played.Cold}, "
                + $"walking {played.Walking * 1000 / Math.Max(1, played.Living) / 10.0:F1}%");
        }

        int changed = Enumerable.Range(0, 151).Count(r => per[150][r] is { } a && per[250][r] is { } b && !a.SequenceEqual(b));
        _o.WriteLine($"ZZH: {changed} of {per[150].Count(r => r is not null)} routes take another way at 250%");
    }

    /// <summary>From the founding centre to 150 seeded tiles (index 0–149) and to the nearest edge (150).</summary>
    private static (long Steep, long Tiles, long Ticks, long Edge) Measure(SimWorld world, List<GridPos>[] routes, int at)
    {
        GeneratedMap map = world.Map;
        GridPos home = world.BandCamp.ToTile();
        var rng = new System.Random((int)world.Seed);
        long steep = 0;
        long tiles = 0;
        long ticks = 0;
        for (int k = 0; k < 150; k++)
        {
            var to = new GridPos(map.MinX + rng.Next(map.Width), map.MinY + rng.Next(map.Height));
            if (to == home || !TerrainRules.IsPassable(map.TerrainAt(to)) || !world.TravelCost.CanReach(home, to))
            {
                continue;
            }

            List<GridPos> route = world.TravelCost.RouteFrom(home, to);
            routes[at + k] = route;
            tiles += route.Count;
            steep += route.Count(t => map.SteepnessAt(t) >= world.Config.SlopeSteepAt);
            ticks += world.TravelCost.TicksBetween(home, to);
        }

        long edge = 0;
        if (world.EdgeNearest(home) is GridPos e && e != home)
        {
            routes[at + 150] = world.TravelCost.RouteFrom(e, home);
            edge = world.TravelCost.TicksBetween(e, home);
        }

        return (steep, tiles, ticks, edge);
    }

    private static (bool Dead, int Alive, int Peak, int Starved, int Cold, long Walking, long Living) Play(SimLoop loop, int years)
    {
        SimWorld world = loop.World;
        int peak = world.Population;
        long walking = 0;
        long living = 0;
        int ticks = years * world.Config.TicksPerYear;
        for (int t = 0; t < ticks; t++)
        {
            loop.StepOnce();
            peak = Math.Max(peak, world.Population);
            foreach (Villager v in world.Villagers)
            {
                if (v.Alive)
                {
                    living++;
                    walking += v.LegTicks > Fixed.Zero ? 1 : 0;
                }
            }
        }

        return (world.Population == 0, world.Population, peak, Dead(world, CauseOfDeath.Starvation), Dead(world, CauseOfDeath.Cold), walking, living);
    }

    private static int Dead(SimWorld world, CauseOfDeath cause) =>
        world.Villagers.Count(v => !v.Alive && v.CauseOfDeath == cause);
}

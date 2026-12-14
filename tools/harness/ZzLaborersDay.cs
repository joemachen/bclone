using System.Reflection;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE LABORERS' DAY MEASUREMENT (D1216, `specs/laborers-day.md`; Joe's Willowdale notes round 2, the logistics study's
// leaks 4–7) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any commit (D420).
//
//   OnSaves — ZZ_SAVES (a folder of COPIES of Joe's saves, one sub-folder a village, the newest .save in each), ZZ_YEARS (3) on.
//   OnEvery — ZzLimits' "every" opening (lodge, fishery and farm raised free; a granary and a warehouse at Year 3), seeds
//             ZZ_SEEDS (1–12), ZZ_YEARS (30).
//   ZZ_SET  — "Property=value,..." set on the loaded config by reflection. ZZ_LABEL names the arm. Code arms are environment
//             variables read in the scratch copy of the sim, never in the repo. ZZ_HERD2=1 raises a typed herdsman limit by
//             the number of barns (a second herdsman a barn).
//
// One ZZL line a run, shares of ADULT ticks (14+). "Walking" is a tick the villager's position moved.
//   walk / walkEmpty   — every walking tick, and those with nothing in hand
//   home / homeEmpty   — walking in TravelingHome (the leg home), and those with nothing in hand
//   clrWalk / clrWork  — the Clearing state while moving (the walk out) and while standing (the felling)
//   haul               — HaulingToStore ticks (the load's walk to a store)
//   coat               — FetchingACoat ticks
//   rest               — Resting or Idle at home
// Then: clearing trips a year and their walk out (median / p90 ticks), tiles cleared a year, laborers (mean), coat trips a year
// and their median ticks, the leg home split by the errand before it (trips a year, % empty), alive, deaths by cause, the herds
// (head at start and end, starved, unshorn at summer's end), and the state hash. ZZH: the leg home by the errand before it.
// ZZC: how clearing spells end, hands on one tile, the limits. ZZB: each barn at the first tick of fall and of winter (head,
// pasture, herdsmen of places, hay held of wanted, tiles cut, shorn, the barn's store and buffer). ZZW: the herdsmen's states
// by season.
public sealed class ZzLaborersDay
{
    private readonly ITestOutputHelper _o;

    public ZzLaborersDay(ITestOutputHelper o) => _o = o;

    private static string Label => Environment.GetEnvironmentVariable("ZZ_LABEL") ?? "base";

    private sealed class Counter : ISimLogger
    {
        public int SheepStarved;

        public LogLevel MinimumLevel => LogLevel.Info;

        public void Log(ulong tick, LogLevel level, string subsystem, string message, LogCategory category = LogCategory.Ordinary)
        {
            if (message.Contains(" starved", StringComparison.Ordinal) && message.StartsWith("One of the ", StringComparison.Ordinal))
            {
                SheepStarved++;
            }
        }
    }

    private static SimConfig Arm(SimConfig c)
    {
        if (Environment.GetEnvironmentVariable("ZZ_SET") is not string set || set.Length == 0)
        {
            return c;
        }

        SimConfig copy = c with { };
        foreach (string pair in set.Split(','))
        {
            string[] kv = pair.Split('=');
            PropertyInfo p = typeof(SimConfig).GetProperty(kv[0]) ?? throw new InvalidOperationException($"no config property {kv[0]}");
            object value = p.PropertyType == typeof(bool) ? bool.Parse(kv[1]) : Convert.ChangeType(kv[1], p.PropertyType, System.Globalization.CultureInfo.InvariantCulture);
            p.SetValue(copy, value);
        }

        return copy;
    }

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder)
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "3");
        string file = Directory.GetFiles(Path.Combine(root, folder), "*.save").OrderByDescending(File.GetLastWriteTimeUtc).First();
        var counter = new Counter();
        SaveOpened opened = SaveFile.Open(file, Arm(ShippedConfig.Load()), counter);
        if (opened.Loop is null) { _o.WriteLine($"ZZL {Label} {folder} refused {opened.Refusal} {opened.Detail}"); return; }
        if (Environment.GetEnvironmentVariable("ZZ_HERD2") == "1")
        {
            SimWorld hw = opened.Loop.World;
            int barns = hw.Workplaces.Count(w => w.Kind == JobKind.Herdsman && !w.IsSite);
            int? was = hw.JobLimits.For(JobKind.Herdsman);
            if (was is int n && barns > 0) { hw.SetJobLimit(JobKind.Herdsman, n + barns); }
            _o.WriteLine($"ZZL {Label} {folder} herdsman limit {was?.ToString() ?? "none"} -> {hw.JobLimits.For(JobKind.Herdsman)?.ToString() ?? "none"}, {barns} barns, seats {string.Join("/", hw.Workplaces.Where(w => w.Kind == JobKind.Herdsman && !w.IsSite).Select(w => w.Places))}");
        }

        Measure(folder, opened.Loop, years, markAt: 0, counter);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnEvery(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_EVERY") != "1") { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "30");
        var counter = new Counter();
        SimLoop loop = SimFactory.CreatePhase0(Arm(ShippedConfig.Load()) with { Seed = (ulong)seed }, counter);
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        HuntingTests.RaiseALodgeFor(world);
        FishingTests.RaiseAFishery(world);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, 3);
        Measure($"every{seed}", loop, years, markAt: 3, counter);
    }

    private static int Pct(List<int> xs, int p)
    {
        if (xs.Count == 0) { return -1; }
        xs.Sort();
        return xs[Math.Min(xs.Count - 1, xs.Count * p / 100)];
    }

    private void Measure(string label, SimLoop loop, int years, int markAt, Counter counter)
    {
        SimWorld world = loop.World;
        SimConfig config = world.Config;
        int y0 = world.Clock.Year, alive0 = world.Population;
        var dead0 = world.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();
        string herd0 = string.Join("/", world.Workplaces.Where(w => w.Kind == JobKind.Herdsman && !w.IsSite).Select(w => $"{w.HerdHead}:{w.WorkerIds.Count}"));
        int starved0 = counter.SheepStarved;

        long adult = 0, walk = 0, walkEmpty = 0, home = 0, homeEmpty = 0, clrWalk = 0, clrWork = 0, haul = 0, coat = 0, rest = 0;
        long laborerSamples = 0, laborerTicks = 0;
        int cleared = 0, coatTrips = 0, unshorn = 0, coatMissed = 0;
        var herdStates = new Dictionary<string, int>();
        var herdTicks = new Dictionary<string, int>();
        var clearOut = new List<int>();
        var coatTicks = new List<int>();
        var prevState = new Dictionary<int, VillagerState>();
        var spellStart = new Dictionary<int, int>();
        var clrWalkRun = new Dictionary<int, int>();
        var lastErrand = new Dictionary<int, VillagerState>();
        var homeBy = new Dictionary<VillagerState, (int Trips, int Empty, long Ticks)>();
        var pos = new Dictionary<int, Point>();
        var clearEnds = new Dictionary<VillagerState, int>();
        long atLogLimit = 0, atStoneLimit = 0;
        int crowdMax = 0; long crowdSum = 0, crowdN = 0;

        int total = config.TicksPerYear * years;
        Season lastSeason = world.Clock.Season;
        int perSeason = config.TicksPerYear / 4;
        for (int t = 0; t < total; t++)
        {
            if (markAt > 0 && t == config.TicksPerYear * markAt)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            foreach (Villager v in world.Villagers)
            {
                if (v.Alive) { pos[v.Id] = v.Position; }
            }

            // Unshorn at summer's end: on the first tick of fall, every barn's head less what was shorn this year.
            bool fallBegins = world.Clock.Season == Season.Fall && lastSeason == Season.Summer;
            bool winterBegins = world.Clock.Season == Season.Winter && lastSeason == Season.Fall;
            if (winterBegins || fallBegins)
            {
                foreach (Workplace w in world.Workplaces)
                {
                    if (w.Kind == JobKind.Herdsman && !w.IsSite && w.HerdHead > 0)
                    {
                        _o.WriteLine($"ZZB {label} {world.Clock} {w.Name} head {w.HerdHead} pasture {world.PastureFor(w)} workers {w.WorkerIds.Count}/{w.Places} hay {world.HayHeldFor(w)}/{world.WinterHayWanted(w)} cut {w.HayCutThisYear}/{world.Zones.WorkGroundTiles(w.Id)} shorn {w.ShornThisYear} short {world.HayIsShort(w)} store {(world.BarnStoreOf(w) is StoreBuilding bs ? $"{bs.Name} {bs.Store.Held}/{bs.Store.Capacity} hay {bs.Store[Goods.Hay]} meat {bs.Store[Goods.Meat]} wool {bs.Store[Goods.Wool]} leather {bs.Store[Goods.Leather]}" : "-")} own {w.Store.Held}");
                    }
                }
            }

            lastSeason = world.Clock.Season;
            if (fallBegins)
            {
                foreach (Workplace w in world.Workplaces)
                {
                    if (w.Kind == JobKind.Herdsman && !w.IsSite && w.HerdHead > 0) { unshorn += Math.Max(0, w.HerdHead - w.ShornThisYear); }
                }
            }

            foreach (Villager hv in world.Villagers)
            {
                if (hv.Alive && world.FindWorkplace(hv.WorkplaceId) is { Kind: JobKind.Herdsman })
                {
                    string hk = $"{world.Clock.Season}:{hv.State}";
                    herdStates[hk] = herdStates.GetValueOrDefault(hk) + 1;
                    herdTicks[world.Clock.Season.ToString()] = herdTicks.GetValueOrDefault(world.Clock.Season.ToString()) + 1;
                }
            }

            loop.StepOnce();
            int tick = (int)world.Tick;

            foreach (Villager v in world.Villagers)
            {
                if (!v.Alive || v.AgeYears < 14) { continue; }
                adult++;
                bool moved = pos.TryGetValue(v.Id, out Point was) && was != v.Position;
                bool empty = !v.IsCarrying;
                VillagerState s = v.State;
                if (v.IsLaborer) { laborerTicks++; }
                if (moved) { walk++; if (empty) { walkEmpty++; } }
                if (s == VillagerState.TravelingHome && moved) { home++; if (empty) { homeEmpty++; } }
                if (s == VillagerState.Clearing) { if (moved) { clrWalk++; } else { clrWork++; } }
                if (s == VillagerState.HaulingToStore) { haul++; }
                if (s == VillagerState.FetchingACoat) { coat++; }
                if ((s == VillagerState.Resting || s == VillagerState.Idle) && !moved) { rest++; }

                prevState.TryGetValue(v.Id, out VillagerState before);
                if (s != before)
                {
                    // A spell ends: its kind's tally.
                    if (before == VillagerState.Clearing && clrWalkRun.TryGetValue(v.Id, out int run))
                    {
                        clearOut.Add(run);
                        clrWalkRun.Remove(v.Id);
                        if (s == VillagerState.HaulingToStore) { cleared++; }
                        clearEnds[s] = clearEnds.TryGetValue(s, out int ce) ? ce + 1 : 1;
                    }

                    if (before == VillagerState.FetchingACoat && spellStart.TryGetValue(v.Id, out int cs))
                    {
                        coatTrips++;
                        coatTicks.Add(tick - cs);
                        coatMissed += v.CoatDays > 0 ? 0 : 1;
                    }

                    if (before == VillagerState.TravelingHome && spellStart.TryGetValue(v.Id, out int hs) && lastErrand.TryGetValue(v.Id, out VillagerState why))
                    {
                        (int tr, int em, long tk) = homeBy.TryGetValue(why, out var x) ? x : (0, 0, 0L);
                        homeBy[why] = (tr + 1, em, tk + (tick - hs));
                    }

                    if (s == VillagerState.TravelingHome)
                    {
                        lastErrand[v.Id] = before;
                        if (empty)
                        {
                            (int tr, int em, long tk) = homeBy.TryGetValue(before, out var x) ? x : (0, 0, 0L);
                            homeBy[before] = (tr, em + 1, tk);
                        }
                    }

                    spellStart[v.Id] = tick;
                    prevState[v.Id] = s;
                }

                if (s == VillagerState.Clearing && moved)
                {
                    clrWalkRun[v.Id] = clrWalkRun.TryGetValue(v.Id, out int r) ? r + 1 : 1;
                }
                else if (s == VillagerState.Clearing && !clrWalkRun.ContainsKey(v.Id))
                {
                    clrWalkRun[v.Id] = 0;
                }
            }

            var crowd = new Dictionary<(int, int), int>();
            foreach (Villager v in world.Villagers)
            {
                if (v.Alive && v.State == VillagerState.Clearing) { crowd[(v.ErrandX, v.ErrandY)] = crowd.TryGetValue((v.ErrandX, v.ErrandY), out int c) ? c + 1 : 1; }
            }

            atLogLimit += world.InStores(Goods.Logs) >= world.StockLimits.For(Goods.Logs) ? 1 : 0;
            atStoneLimit += world.InStores(Goods.Stone) >= world.StockLimits.For(Goods.Stone) ? 1 : 0;
            foreach (int c in crowd.Values) { crowdMax = Math.Max(crowdMax, c); crowdSum += c; crowdN++; }
            if (t % perSeason == 0) { laborerSamples++; }
        }

        var died = world.Villagers.Where(v => !v.Alive && !dead0.Contains(v.Id) && v.State != VillagerState.Left).ToList();
        int left = world.Villagers.Count(v => v.State == VillagerState.Left && !dead0.Contains(v.Id));
        string herd1 = string.Join("/", world.Workplaces.Where(w => w.Kind == JobKind.Herdsman && !w.IsSite).Select(w => $"{w.HerdHead}:{w.WorkerIds.Count}"));
        double a = Math.Max(1, adult) / 100.0;
        double yrs = years;
        string homes = string.Join(" ", homeBy.OrderByDescending(kv => kv.Value.Ticks).Take(8)
            .Select(kv => $"{kv.Key}:{kv.Value.Trips / yrs:F0}/y,{100.0 * kv.Value.Empty / Math.Max(1, kv.Value.Trips):F0}%e,{kv.Value.Ticks / (double)Math.Max(1, kv.Value.Trips):F0}t"));
        _o.WriteLine($"ZZL {Label} {label} Y{y0}+{years} alive {alive0}->{world.Population} "
            + $"walk {walk / a:F1} walkEmpty {walkEmpty / a:F1} home {home / a:F1} homeEmpty {homeEmpty / a:F1} "
            + $"clrWalk {clrWalk / a:F1} clrWork {clrWork / a:F1} haul {haul / a:F1} coat {coat / a:F2} rest {rest / a:F1} "
            + $"| clearTrips {clearOut.Count / yrs:F0}/y out p50 {Pct(clearOut, 50)} p90 {Pct(clearOut, 90)} tiles {cleared / yrs:F0}/y "
            + $"laborers {laborerTicks / (double)Math.Max(1, total):F1} coatTrips {coatTrips / yrs:F0}/y p50 {Pct(coatTicks, 50)} missed {coatMissed / yrs:F0}/y "
            + $"| old {died.Count(v => v.CauseOfDeath == CauseOfDeath.OldAge)} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} "
            + $"cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} other {died.Count(v => v.CauseOfDeath is not (CauseOfDeath.OldAge or CauseOfDeath.Starvation or CauseOfDeath.Cold))} left {left} "
            + $"| herds {herd0} -> {herd1} sheepStarved {counter.SheepStarved - starved0} unshorn {unshorn / yrs:F0}/y "
            + $"| logs {world.InStores(Goods.Logs)} stone {world.InStores(Goods.Stone)} hash {Kith.Sim.Determinism.StateHash.Compute(world):X16}");
        _o.WriteLine($"ZZH {Label} {label} home-legs by the errand before: {homes}");
        foreach (string season in new[] { "Spring", "Summer", "Fall" })
        {
            int tot = herdTicks.GetValueOrDefault(season);
            _o.WriteLine($"ZZW {Label} {label} {season}: " + string.Join(" ", herdStates.Where(k => k.Key.StartsWith(season + ":")).OrderByDescending(k => k.Value).Take(10).Select(k => $"{k.Key[(season.Length + 1)..]}:{100.0 * k.Value / Math.Max(1, tot):F0}%")));
        }

        _o.WriteLine($"ZZC {Label} {label} clearing spells end in: {string.Join(" ", clearEnds.OrderByDescending(k => k.Value).Select(k => $"{k.Key}:{k.Value / yrs:F0}/y"))} "
            + $"| hands on one tile: mean {crowdSum / (double)Math.Max(1, crowdN):F2} max {crowdMax} | limits logs {world.StockLimits.For(Goods.Logs)} ({100.0 * atLogLimit / total:F0}% of ticks at it) stone {world.StockLimits.For(Goods.Stone)} ({100.0 * atStoneLimit / total:F0}%) | painted {world.Zones.HarvestTiles} with something {world.Zones.PaintedHarvest.Count(i => world.HasSomethingToHarvest(world.Zones.PositionOf(i)))}");
    }

    public static IEnumerable<object[]> Saves()
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return new[] { new object[] { "none" } }; }
        return Directory.GetDirectories(root).Select(d => new object[] { Path.GetFileName(d) });
    }

    public static IEnumerable<object[]> Seeds()
    {
        IEnumerable<int> seeds = Enumerable.Range(1, 12);
        if (Environment.GetEnvironmentVariable("ZZ_SEEDS") is string listed)
        {
            seeds = listed.Split(',').Select(int.Parse);
        }

        return seeds.Select(s => new object[] { s });
    }
}

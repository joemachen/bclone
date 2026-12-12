using System.Reflection;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE "FOOD REACHES THE TABLE" MEASUREMENT HARNESS (`specs/food-reaches-the-table.md §4`) — kept in tools/harness/, COPIED into
// tests/Kith.Sim.Tests/ to run and DELETED from there before any commit (D420).
//
//   OnSaves — ZZ_SAVES (a folder of COPIES of Joe's saves, one sub-folder a run, the newest .save in each), ZZ_YEARS (3) on.
//   OnEvery — ZzLimits' "every" opening (the played opening, a lodge, a fishery and a farm raised free; a granary and a warehouse at
//             Year 3), seeds ZZ_SEEDS (1–12), ZZ_YEARS (30). The only harness opening that eats more than one food.
//   ZZ_SET  — "Property=value,..." set on the loaded config by reflection, so one harness file serves every build's knobs.
//   ZZ_LABEL names the arm.
//
// One ZZF line a run. Season means (sampled at each season's first tick): plain = a year or more on one food, rundown = three; the
// meat in the larders; the food in every workplace buffer and the most in one; hunters seated. Shares of adult ticks (14+): fetching
// food (FetchingFromStore), clearing a buffer. Alive at the start and the end, deaths by cause, and the barns' buffers at the end.
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzFoodTable --logger "console;verbosity=detailed"`; delete.
public sealed class ZzFoodTable
{
    private readonly ITestOutputHelper _o;

    public ZzFoodTable(ITestOutputHelper o) => _o = o;

    private static string Label => Environment.GetEnvironmentVariable("ZZ_LABEL") ?? "base";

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
        SaveOpened opened = SaveFile.Open(file, Arm(ShippedConfig.Load()));
        if (opened.Loop is null) { _o.WriteLine($"ZZF {Label} {folder} refused"); return; }
        Measure(folder, opened.Loop, years, markAt: 0);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnEvery(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_EVERY") != "1") { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "30");
        SimLoop loop = SimFactory.CreatePhase0(Arm(ShippedConfig.Load()) with { Seed = (ulong)seed }, new Kith.Sim.Logging.InMemoryLogSink());
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        HuntingTests.RaiseALodgeFor(world);
        FishingTests.RaiseAFishery(world);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, 3);
        Measure($"every{seed}", loop, years, markAt: 3);
    }

    private void Measure(string label, SimLoop loop, int years, int markAt)
    {
        SimWorld world = loop.World;
        SimConfig config = world.Config;
        int y0 = world.Clock.Year, alive0 = world.Population;
        var dead0 = world.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();
        int perSeason = config.TicksPerYear / 4;
        long samples = 0, plain = 0, rundown = 0, larderMeat = 0, inBuffers = 0, hunters = 0;
        int mostInOne = 0;
        long adultTicks = 0, fetching = 0, clearing = 0;
        VillagerState lastState = VillagerState.Idle;

        for (int t = 0; t < config.TicksPerYear * years; t++)
        {
            if (markAt > 0 && t == config.TicksPerYear * markAt)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            if (t > 0 && t % config.TicksPerYear == 0)
            {
                // The year's ledger (D387's birth gate): what came into being against what was eaten, the births, the herds.
                _o.WriteLine($"ZZY {Label} {label} y{t / config.TicksPerYear} produced {world.FoodProducedLastYear} eaten {world.FoodEatenLastYear} "
                    + $"feedsOneMore {world.TheHarvestFeedsOneMore()} holds {world.FoodTheVillageHolds()} pop {world.Population} "
                    + $"barns {string.Join("/", world.Workplaces.Where(w => w.Kind == JobKind.Herdsman && !w.IsSite).Select(w => $"{world.FoodIn(w.Store)}:{w.HerdHead}"))}");
            }

            if (t % perSeason == 0)
            {
                samples++;
                foreach (Villager v in world.Villagers)
                {
                    if (!v.Alive) { continue; }
                    plain += v.PlainSeasons >= config.HealthPlainDietSeasons ? 1 : 0;
                    rundown += v.PlainSeasons >= config.HealthRunDownSeasons ? 1 : 0;
                }

                larderMeat += world.Households.Sum(h => h.Stockpile[Goods.Meat]);
                foreach (Workplace w in world.Workplaces)
                {
                    int food = world.FoodIn(w.Store);
                    inBuffers += food;
                    mostInOne = Math.Max(mostInOne, food);
                    hunters += w.Kind == JobKind.Hunter ? w.WorkerIds.Count : 0;
                }
            }

            loop.StepOnce();
            if (Environment.GetEnvironmentVariable("ZZ_TRACE") is string traced && world.Villagers.FirstOrDefault(x => x.FullName == traced) is Villager tv
                && (tv.Alive || tv.DiedAtTick == world.Tick - 1) && (tv.State != lastState || t % 50 == 0))
            {
                lastState = tv.State;
                Household? th = world.Households.FirstOrDefault(x => x.Id == tv.HouseholdId);
                _o.WriteLine($"ZZT {world.Tick} {tv.State} at {tv.Tile} errand ({tv.ErrandX},{tv.ErrandY}) carried {world.FoodIn(tv.Carried)} "
                    + $"larder {(th is null ? -1 : world.FoodIn(th.Stockpile))} hunger {tv.Hunger} note {tv.WorkNote}");
            }

            foreach (Villager v in world.Villagers)
            {
                if (!v.Alive || v.AgeYears < 14) { continue; }
                adultTicks++;
                fetching += v.State == VillagerState.FetchingFromStore ? 1 : 0;
                clearing += v.State == VillagerState.ClearingABuffer ? 1 : 0;
            }
        }

        var died = world.Villagers.Where(v => !v.Alive && !dead0.Contains(v.Id) && v.State != VillagerState.Left).ToList();
        int left = world.Villagers.Count(v => v.State == VillagerState.Left && !dead0.Contains(v.Id));
        string barns = string.Join("/", world.Workplaces.Where(w => w.Kind == JobKind.Herdsman && !w.IsSite).Select(w => world.FoodIn(w.Store)));
        foreach (Villager v in died.Where(v => v.CauseOfDeath == CauseOfDeath.Starvation))
        {
            Household? h = world.Households.FirstOrDefault(x => x.Id == v.HouseholdId);
            _o.WriteLine($"ZZD {Label} {label} starved {v.FullName} age {v.AgeYears} tick {v.DiedAtTick} hh {v.HouseholdId} "
                + $"home {h?.HomeTile} larderNow {(h is null ? -1 : world.FoodIn(h.Stockpile))} shelves {world.FoodInGranaries()} job {v.WorkplaceId}");
        }

        double s = Math.Max(1, samples);
        double a = Math.Max(1, adultTicks);
        _o.WriteLine($"ZZF {Label} {label} Y{y0}+{years} alive {alive0}->{world.Population} plain {plain / s:F1} rundown {rundown / s:F1} "
            + $"larderMeat {larderMeat / s:F0} buffers {inBuffers / s:F0} mostInOne {mostInOne} hunters {hunters / s:F1} "
            + $"fetch% {100.0 * fetching / a:F2} clear% {100.0 * clearing / a:F2} "
            + $"old {died.Count(v => v.CauseOfDeath == CauseOfDeath.OldAge)} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} "
            + $"cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} other {died.Count(v => v.CauseOfDeath is not (CauseOfDeath.OldAge or CauseOfDeath.Starvation or CauseOfDeath.Cold))} "
            + $"left {left} barnsEnd {barns} hash {Kith.Sim.Determinism.StateHash.Compute(world):X16}");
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

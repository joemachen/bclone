using System.Collections.Concurrent;
using System.Globalization;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1381's MEASUREMENTS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ of a scratch worktree to run and DELETED after.
//
//   ZZ_SAVES=<folder of save folders, a COPY>  dotnet test ... -c Release --filter FullyQualifiedName~ZzOrchardYears.Read
//     one ZZR line a save, read and never stepped: village, file, tick, year, alive, forage ever gathered, foragers seated, orchard known.
//   ZZ_SAVE_LIST=<file of save paths>  ZZ_TO_YEAR=45  ... ~ZzOrchardYears.StepOn
//     one ZZT line a year from each save, run on unattended to that year: the forage ever gathered, alive, foragers.
//   ZZ_SAVE=<one save>  ZZ_RUNS=400  ... ~ZzOrchardYears.FirstFever
//     the winter fever first comes, posed: herbs not learned, no hut keeper and no remedy, from the next autumn's turn, a fresh
//     generator a run; one ZZF line: winters with a fever, winters with a fever death, deaths.
public sealed class ZzOrchardYears
{
    private readonly ITestOutputHelper _o;

    public ZzOrchardYears(ITestOutputHelper o) => _o = o;

    private static string Env(string name, string otherwise = "") => Environment.GetEnvironmentVariable(name) ?? otherwise;

    private static int Foragers(SimWorld w) => w.Workplaces.Where(p => p.Kind == JobKind.Forager && !p.IsSite).Sum(p => p.WorkerIds.Count);

    [Fact]
    public void Read()
    {
        var lines = new ConcurrentBag<string>();
        string[] all = Directory.GetFiles(Env("ZZ_SAVES"), "*.save", SearchOption.AllDirectories);
        Parallel.ForEach(all, new ParallelOptions { MaxDegreeOfParallelism = 6 }, p =>
        {
            string village = Path.GetFileName(Path.GetDirectoryName(p)) ?? p;
            SaveOpened opened = SaveFile.Open(p, ShippedConfig.Load());
            if (opened.Loop is not SimLoop loop)
            {
                lines.Add($"ZZX {village} {Path.GetFileName(p)} refused {opened.Refusal}");
                return;
            }

            SimWorld w = loop.World;
            lines.Add($"ZZR {village} {Path.GetFileName(p).Replace(' ', '_')} {w.Tick} {w.Clock.Year} {w.Villagers.Count(v => v.Alive)} {w.ForagedEver} {Foragers(w)} "
                + $"{(w.OrchardLearned ? 1 : 0)} {File.GetLastWriteTimeUtc(p):yyyy-MM-dd}");
        });
        foreach (string l in lines.OrderBy(l => l, StringComparer.Ordinal))
        {
            _o.WriteLine(l);
        }
    }

    [Fact]
    public void StepOn()
    {
        int to = int.Parse(Env("ZZ_TO_YEAR", "45"), CultureInfo.InvariantCulture);
        var lines = new ConcurrentBag<string>();
        Parallel.ForEach(File.ReadAllLines(Env("ZZ_SAVE_LIST")).Where(l => l.Length > 0), new ParallelOptions { MaxDegreeOfParallelism = 6 }, p =>
        {
            string village = Path.GetFileName(Path.GetDirectoryName(p)) ?? p;
            if (SaveFile.Open(p, ShippedConfig.Load()).Loop is not SimLoop loop)
            {
                return;
            }

            SimWorld w = loop.World;
            int year = 0;
            while (w.Clock.Year <= to)
            {
                if (w.Clock.Year != year)
                {
                    year = w.Clock.Year;
                    lines.Add($"ZZT {village} {w.Tick} {year:000} {w.Villagers.Count(v => v.Alive)} {w.ForagedEver} {Foragers(w)}");
                }

                loop.StepOnce();
            }
        });
        foreach (string l in lines.OrderBy(l => l, StringComparer.Ordinal))
        {
            _o.WriteLine(l);
        }
    }

    /// <summary>ZZ_SAVES at a higher number (ZZ_FORAGE): which villages keep the orchard, which would wait — a ZZK line for each newest save.</summary>
    [Fact]
    public void Keep()
    {
        SimConfig raised = ShippedConfig.Load() with { OrchardUnlockForage = int.Parse(Env("ZZ_FORAGE", "35000"), CultureInfo.InvariantCulture) };
        foreach (string dir in Directory.GetDirectories(Env("ZZ_SAVES")).OrderBy(d => d, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(dir, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is null || SaveFile.Open(newest, raised).Loop is not SimLoop loop)
            {
                continue;
            }

            SimWorld w = loop.World;
            bool before = w.OrchardLearned;
            loop.Step(w.Config.TicksPerYear);
            _o.WriteLine($"ZZK {Path.GetFileName(dir)} Y{w.Clock.Year} asks {w.Config.OrchardUnlockForage} forage {w.ForagedEver} had {before} can-plant-a-year-on {w.IsUnlocked(BuildingKind.Orchard)} "
                + $"bees {w.IsUnlocked(BuildingKind.Apiary)}");
        }
    }

    [Fact]
    public void FirstFever()
    {
        string save = Env("ZZ_SAVE");
        int runs = int.Parse(Env("ZZ_RUNS", "400"), CultureInfo.InvariantCulture);
        int fevered = 0, deadly = 0, deaths = 0, cases = 0, weakSum = 0;
        Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i =>
        {
            SimLoop loop = SaveFile.Open(save, ShippedConfig.Load()).Loop!;
            SimWorld w = loop.World;
            w.Rng = new DeterministicRandom((ulong)(i + 1) * 7919UL);
            while (w.Clock.Season != Season.Winter)
            {
                loop.StepOnce();
                NoHerbs(w);
            }

            int year = w.Clock.Year;
            int before = w.Villagers.Count(v => !v.Alive && v.CauseOfDeath == CauseOfDeath.Fever);
            int weak = w.Villagers.Count(v => v.Alive && w.IsWeakAgainstFever(v));
            // The winter, and the fever's ten days past its last.
            for (int t = 0; t < (w.Config.DaysPerSeason + 12) * w.Config.TicksPerDay; t++)
            {
                NoHerbs(w);
                loop.StepOnce();
            }

            int died = w.Villagers.Count(v => !v.Alive && v.CauseOfDeath == CauseOfDeath.Fever) - before;
            int had = w.Villagers.Count(v => v.FeverYear == year);
            Interlocked.Add(ref weakSum, weak);
            Interlocked.Add(ref cases, had);
            Interlocked.Add(ref deaths, died);
            if (had > 0) { Interlocked.Increment(ref fevered); }
            if (died > 0) { Interlocked.Increment(ref deadly); }
        });
        _o.WriteLine($"ZZF {Path.GetFileName(Path.GetDirectoryName(save))} runs {runs} weak/run {(double)weakSum / runs:0.0} winters-with-fever {fevered} winters-with-a-death {deadly} deaths {deaths} cases {cases}");

        static void NoHerbs(SimWorld w)
        {
            w.FirstIllnessTick = null;
            foreach (Workplace p in w.Workplaces)
            {
                if (p.Kind == JobKind.Herbalist)
                {
                    p.Store.TakeAll(Goods.Remedy);
                    p.Store.TakeAll(Goods.Herbs);
                }
            }
        }
    }
}

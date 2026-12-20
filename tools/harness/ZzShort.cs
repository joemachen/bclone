using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⚠️ SINCE D1329 THE SIM SHARES THE SHORTAGE ITSELF, so KEEP is his numbers with the rule on; D1328's KEEP needs the rule switched off
// (`LabourQuota.WithTheShortageShared` returning what it was given).
// ⛔ JOE'S ELDERWOOD, YEARS 74 TO 82 (D1328) — his trade numbers as they stand (KEEP) beside a shortage shared out (s), nomads off (-n)
// or on (-N), and the midwinter fire on five nights and on ten. From a COPY of a save. Kept in tools/harness/, COPIED into
// tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
//   cp tools/harness/ZzShort.cs tests/Kith.Sim.Tests/
//   ZZ_SAVE=<copy>.save ZZ_YEARS=8 ZZ_ARMS=KEEP-n,s-n,KEEP-N dotnet test tests/Kith.Sim.Tests -c Release --filter ZzShort --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzShort.cs
public sealed class ZzShort
{
    private readonly ITestOutputHelper _o;

    public ZzShort(ITestOutputHelper o) => _o = o;

    private static readonly JobKind[] Food = { JobKind.Farmer, JobKind.Fisher, JobKind.Hunter, JobKind.Forager };

    [Fact]
    public void Arms()
    {
        string save = Environment.GetEnvironmentVariable("ZZ_SAVE")!;
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "10");
        string[] arms = Environment.GetEnvironmentVariable("ZZ_ARMS")!.Split(',');
        SimConfig config = ShippedConfig.Load();
        Parallel.ForEach(arms, arm =>
        {
            SimLoop loop = SaveFile.Open(save, config).Loop!;
            SimWorld w = loop.World;
            var lines = new List<string>();
            lines.Add($"ZZ {arm} start {w.Clock} pop {w.Population} nomads {w.NomadsEnabled}");
            if (arm.Contains('n'))
            {
                w.NomadsEnabled = false;
            }

            if (arm.Contains('N'))
            {
                w.NomadsEnabled = true;
            }

            var asked = JobLimits.Kinds.ToDictionary(k => k, k => w.JobLimits.For(k));
            int dead = w.Villagers.Count(v => v.DiedAtTick is not null), all = w.Villagers.Count;
            for (int y = 0; y < years; y++)
            {
                long builders = 0, farmers = 0, n = 0, open = 0;
                for (int t = 0; t < config.TicksPerYear; t++)
                {
                    if (arm.Contains('s') && w.Tick % (ulong)config.TicksPerSeason == 0)
                    {
                        Share(w, asked);
                    }

                    loop.StepOnce();
                    if (w.Tick % 4 == 0)
                    {
                        n++;
                        builders += Holding(w, JobKind.Builder);
                        farmers += Holding(w, JobKind.Farmer);
                        open += w.AnyTavernOpen ? 1 : 0;
                    }
                }

                int repairs = w.BuildQueue().Count;
                int deadNow = w.Villagers.Count(v => v.DiedAtTick is not null);
                int born = w.Villagers.Skip(all).Count(v => v.AgeYears <= 1);
                int came = w.Villagers.Count - all - born;
                lines.Add($"ZZ {arm} {w.Clock} pop {w.Population} able {w.AbleAdults} asked {asked.Values.Sum(v => v ?? 0)} builders {(double)builders / n:0.0} farmers {(double)farmers / n:0.0} waiting {repairs} made {w.FoodProducedLastYear} ate {w.FoodEatenLastYear} held {w.FoodTheVillageHolds()} born {born} came {came} died {deadNow - dead} tavern open {100 * open / n}%");
                dead = deadNow;
                all = w.Villagers.Count;
            }

            lock (_o)
            {
                lines.ForEach(_o.WriteLine);
            }
        });
    }

    [Fact]
    public void Nights()
    {
        string save = Environment.GetEnvironmentVariable("ZZ_SAVE")!;
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "6");
        Parallel.ForEach(new[] { 5, 10 }, nights =>
        {
            SimLoop loop = SaveFile.Open(save, ShippedConfig.Load() with { MidwinterFireNights = nights }).Loop!;
            SimWorld w = loop.World;
            var lines = new List<string>();
            for (int y = 0; y < years; y++)
            {
                var came = new SortedDictionary<int, int>();
                int dead = w.Villagers.Count(v => v.DiedAtTick is not null);
                for (int t = 0; t < w.Config.TicksPerYear; t++)
                {
                    var at = w.Villagers.Where(v => v.State == VillagerState.AtTheMidwinterFire).Select(v => v.Id).ToHashSet();
                    loop.StepOnce();
                    int now = w.Villagers.Count(v => v.State == VillagerState.AtTheMidwinterFire && !at.Contains(v.Id));
                    if (now > 0)
                    {
                        came[w.Clock.DayOfSeason] = came.GetValueOrDefault(w.Clock.DayOfSeason) + now;
                    }
                }

                lines.Add($"ZZ nights {nights} {w.Clock} pop {w.Population} died {w.Villagers.Count(v => v.DiedAtTick is not null) - dead} made {w.FoodProducedLastYear} wood {w.FirewoodInWarehouses()} came {came.Values.Sum()}: {string.Join(" ", came.Select(c => $"{c.Key}:{c.Value}"))}");
            }

            lock (_o)
            {
                lines.ForEach(_o.WriteLine);
            }
        });
    }

    private static int Holding(SimWorld w, JobKind kind)
    {
        var at = new HashSet<int>(w.Workplaces.Where(p => p.Kind == kind && !p.IsSite).Select(p => p.Id));
        return w.Villagers.Count(v => v.Alive && at.Contains(v.WorkplaceId));
    }

    private static void Share(SimWorld w, Dictionary<JobKind, int?> asked)
    {
        var give = asked.Where(a => a.Value is not null).ToDictionary(a => a.Key, a => Math.Min(a.Value!.Value, LabourQuota.TotalCapacityFor(w, a.Key)));
        int over = give.Values.Sum() - w.AbleAdults;
        while (over > 0)
        {
            KeyValuePair<JobKind, int>[] rest = give.Where(g => g.Value > 0 && !Food.Contains(g.Key)).ToArray();
            if (rest.Length == 0)
            {
                break;
            }

            JobKind most = rest.OrderByDescending(g => g.Value).ThenBy(g => g.Key == JobKind.Builder ? 1 : 0).ThenByDescending(g => (int)g.Key).First().Key;
            give[most]--;
            over--;
        }

        foreach ((JobKind k, int v) in give)
        {
            w.JobLimits.Set(k, v);
        }
    }
}

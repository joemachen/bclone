using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ A SPRING IN THEIR STEP (D1331, specs/minstrels-and-bonfire.md 6.3) — Joe's villages, from COPIES of their saves, walked a season once, twice and
// three times as fast (ZZ_TIMES), each on top of the season without hunger, and a year on. Every arm is run from ZZ_STARTS days of one spring and the
// sums averaged, for one run of a village wobbles by more than most of what is looked for. ZZS a village and arm, ZZT all of them together.
// Kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
//   ZZ_SAVES=<copy> ZZ_PICK=a,b ZZ_TIMES=1,2,3 ZZ_STARTS=5,8,11,14,17 dotnet test tests/Kith.Sim.Tests -c Release --filter ZzSpring --logger "console;verbosity=detailed"
public sealed class ZzSpring
{
    private readonly ITestOutputHelper _o;

    public ZzSpring(ITestOutputHelper o) => _o = o;

    private static readonly string[] What =
    {
        "walking%", "trips", "goods", "food made", "meals", "food held", "sites waiting", "standing", "people", "died", "tiles walked", "idle%",
    };

    [Fact]
    public void Arms()
    {
        string folder = Environment.GetEnvironmentVariable("ZZ_SAVES")!;
        int[] times = Environment.GetEnvironmentVariable("ZZ_TIMES")!.Split(',').Select(int.Parse).ToArray();
        int[] starts = Environment.GetEnvironmentVariable("ZZ_STARTS")!.Split(',').Select(int.Parse).ToArray();
        string[] names = Environment.GetEnvironmentVariable("ZZ_PICK")!.Split(',');
        var found = new Dictionary<(string, int), (double[] Season, double[] Year)>();
        Parallel.ForEach(names.SelectMany(n => times.SelectMany(t => starts.Select(s => (Name: n, Times: t, Start: s)))), x =>
        {
            (double[] season, double[] year) = Run(Directory.GetFiles(Path.Combine(folder, x.Name), "*.save"), x.Times, x.Start);
            lock (found)
            {
                (double[] a, double[] b) = found.GetValueOrDefault((x.Name, x.Times), (new double[What.Length], new double[What.Length]));
                found[(x.Name, x.Times)] = (a.Zip(season, (p, q) => p + (q / starts.Length)).ToArray(), b.Zip(year, (p, q) => p + (q / starts.Length)).ToArray());
            }
        });

        foreach (string when in new[] { "season", "year" })
        {
            _o.WriteLine($"ZZ {when}: {string.Join(" | ", What)}");
            foreach (string name in names)
            {
                foreach (int t in times)
                {
                    _o.WriteLine($"ZZS {when} x{t} {name}: {Row(when == "season" ? found[(name, t)].Season : found[(name, t)].Year)}");
                }
            }

            foreach (int t in times)
            {
                double[] all = new double[What.Length];
                int[] more = new int[What.Length];
                foreach (string name in names)
                {
                    double[] here = when == "season" ? found[(name, t)].Season : found[(name, t)].Year, none = when == "season" ? found[(name, times[0])].Season : found[(name, times[0])].Year;
                    for (int i = 0; i < all.Length; i++)
                    {
                        all[i] += here[i] / names.Length;
                        more[i] += here[i] > none[i] ? 1 : 0;
                    }
                }

                _o.WriteLine($"ZZT {when} x{t}: {Row(all)}  more than x{times[0]} in: {string.Join(" ", more)} of {names.Length}");
            }
        }
    }

    private static string Row(double[] of) => string.Join(" | ", of.Select(v => v.ToString("0.#")));

    private static (double[] Season, double[] Year) Run(string[] saves, int times, int start)
    {
        SimConfig config = ShippedConfig.Load() with { MidwinterFire = false, MinstrelComes = false, SongWalkTimes = times };
        SimLoop? loop = null;
        foreach (string save in saves)
        {
            SimLoop one = SaveFile.Open(save, config).Loop!;
            loop = loop is null || one.World.Tick > loop.World.Tick ? one : loop;
        }

        SimWorld w = loop!.World;
        int year = w.Config.TicksPerYear, day = w.Config.TicksPerDay;
        loop.Step(year - (int)(w.Tick % (ulong)year) + ((start - 1) * day));
        ulong until = w.Tick + (ulong)(30 * day) - 1UL;
        w.Minstrel = new Minstrel { DrawnById = 1, DrawnByName = "Smith", DrawnBySkill = 1, DrawnYear = 1, NextYear = 9999, NotHungryUntil = until, SpringyUntil = until };

        var made = Made(w);
        int dead = w.Villagers.Count(v => !v.Alive);
        long walking = 0, idle = 0, people = 0, trips = 0, meals = 0;
        double tiles = 0;
        var was = new Dictionary<int, (Point At, GridPos To)>();
        double[] season = Array.Empty<double>();
        for (int t = 1; t <= year; t++)
        {
            foreach (Villager v in w.Villagers)
            {
                if (v.Alive)
                {
                    was[v.Id] = (v.Position, v.LegTarget);
                }
            }

            loop.StepOnce();
            foreach (Villager v in w.Villagers)
            {
                if (!v.Alive)
                {
                    continue;
                }

                people++;
                meals += v.JustAte ? 1 : 0;
                idle += v.State == VillagerState.Idle ? 1 : 0;
                if (was.TryGetValue(v.Id, out (Point At, GridPos To) before) && before.At != v.Position)
                {
                    walking++;
                    tiles += before.At.DistanceTo(v.Position).RawBits / (double)Fixed.One.RawBits;
                    trips += before.To != v.LegTarget ? 1 : 0;
                }
            }

            if (t == 30 * day)
            {
                season = Now();
            }
        }

        return (season, Now());

        double[] Now()
        {
            (long goods, long food) = Made(w);
            return new[]
            {
                100.0 * walking / people, trips, goods - made.Goods, food - made.Food, meals, w.FoodTheVillageHolds(), w.BuildQueue().Count,
                w.Workplaces.Count(p => !p.IsSite) + w.Households.Count(h => h.HasHome), w.Population, w.Villagers.Count(v => !v.Alive) - dead, tiles, 100.0 * idle / people,
            };
        }
    }

    private static (long Goods, long Food) Made(SimWorld w)
    {
        long goods = 0, food = 0;
        foreach (Workplace p in w.Workplaces)
        {
            foreach ((Goods good, int n) in p.MadeEver)
            {
                if (w.GoodsCatalog.Edible(good))
                {
                    food += n;
                }
                else
                {
                    goods += n;
                }
            }
        }

        return (goods, food);
    }
}

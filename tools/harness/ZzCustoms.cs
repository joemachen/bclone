using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE MIDWINTER FIRE AND THE MINSTREL, STEPPED ON JOE'S VILLAGES (`specs/minstrels-and-bonfire.md §11`, D1324) — each valley of ZZ_PICK
// stepped ZZ_YEARS on from a COPY of his save, with the two customs on and off (ZZ_ON=1|0), one line a year. Kept in tools/harness/,
// COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
//   cp tools/harness/ZzCustoms.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> ZZ_PICK=a,b ZZ_YEARS=8 ZZ_ON=1 dotnet test tests/Kith.Sim.Tests -c Release --filter ZzCustoms --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzCustoms.cs
public sealed class ZzCustoms
{
    private readonly ITestOutputHelper _o;

    public ZzCustoms(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Stepped()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        bool on = Environment.GetEnvironmentVariable("ZZ_ON") != "0";
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "8");
        SimConfig config = ShippedConfig.Load() with
        {
            MidwinterFire = on,
            MinstrelComes = on,
            SongFasterPercent = int.Parse(Environment.GetEnvironmentVariable("ZZ_FASTER") ?? "10"),
        };
        Parallel.ForEach(Environment.GetEnvironmentVariable("ZZ_PICK")!.Split(','), name =>
        {
            SimLoop? loop = null;
            foreach (string save in Directory.GetFiles(Path.Combine(folder, name), "*.save"))
            {
                SimLoop one = SaveFile.Open(save, config).Loop!;
                loop = loop is null || one.World.Tick > loop.World.Tick ? one : loop;
            }

            SimWorld w = loop!.World;
            int cold = 0, sung = 0;
            Dictionary<JobKind, int> made = MadeByTrade(w);
            for (int y = 0; y < years; y++)
            {
                if (Enum.TryParse(Environment.GetEnvironmentVariable("ZZ_HUM"), out JobKind hum))
                {
                    HumAllYear(w, hum);
                }

                int masters = w.Villagers.Sum(v => v.Skills.Count(s => s.Mastered));
                int moments = w.Moments.Count;
                int diedBefore = w.Villagers.Count(v => v.DiedAtTick is not null);
                int stood = 0;
                for (int t = 0; t < w.Config.TicksPerYear; t++)
                {
                    loop.StepOnce();
                    foreach (Villager v in w.Villagers)
                    {
                        if (v.State == VillagerState.WalkingToTheMidwinterFire && v.Cold >= w.Config.ExposureThreshold * w.Config.SeekShelterPercent / 100)
                        {
                            cold++;
                        }

                        stood += v.State == VillagerState.AtTheMidwinterFire ? 1 : 0;
                    }
                }

                MidwinterFire? f = w.MidwinterFire;
                int adults = w.Villagers.Count(v => v.Alive && v.CanWork);
                int came = w.Villagers.Count(v => v.Alive && v.LastMidwinterFireDay != 0 && w.Today - v.LastMidwinterFireDay < 4 * w.Config.DaysPerSeason);
                int near = f is null ? 0 : w.Villagers.Count(v => v.Alive && v.CanWork && w.HouseholdOf(v) is { HasHome: true } h && w.TheFireWithinReachOf(h) is not null);
                int heard = w.Villagers.Count(v => v.Alive && v.HeardSkill != 0 && w.HeardAtTheFire(v, v.HeardSkill));
                Dictionary<JobKind, int> now = MadeByTrade(w);
                string output = string.Join(" ", now.Where(k => k.Value > made.GetValueOrDefault(k.Key)).OrderBy(k => k.Key).Select(k => $"{k.Key}={k.Value - made.GetValueOrDefault(k.Key)}"));
                made = now;
                string hums = w.TheSongHummed is SungSong h2 ? $"{h2.Title} ({w.Config.SkillWithId(h2.Skill)?.GrownBy}) until {w.Minstrel!.HummedUntil}" : "nothing";
                string songs = string.Concat(w.Songs.Skip(sung).Select(s => $"\nZZS {name} Y{s.Year} {s.Kind} [{s.Key}] {s.Title}\n   {string.Join("\n   ", s.Lines)}"));
                sung = w.Songs.Count;
                string say = string.Join(" | ", w.Moments.Skip(moments).Where(m => m.Title.Contains("midwinter", StringComparison.Ordinal)).Select(m => m.Body));
                lock (_o)
                {
                    _o.WriteLine($"ZZC {name} on={on} {w.Clock} pop {w.Population} adults {adults} masters {w.Villagers.Sum(v => v.Skills.Count(s => s.Mastered)) - masters} died {w.Villagers.Count(v => v.DiedAtTick is not null) - diedBefore} "
                        + $"food {w.FoodTheVillageHolds()} wood {w.FirewoodInWarehouses()} | fire {(f is null ? "none" : $"{f.Wood} ({f.FromDarkHouses} dark) at {f.At} winters {f.Winters} none {f.NoneInYear}/{f.NoneBecause}")} near {near} came {came} stood {stood} heard {heard} cold {cold} {say} | minstrel {(w.Minstrel is null ? "none" : $"{w.WhoDrewTheMinstrel(w.Minstrel)} visits {w.Minstrel.Visits} last {w.Minstrel.LastYear} next {w.Minstrel.NextYear}")} hums {hums} | made {output}{songs}");
                }
            }
        });
    }

    /// <summary>
    /// ⭐ Nobody needing to eat (§6.2, D1326): ZZ_FULL=0,30 — the village stepped to the 11th of spring, made full of song for that many days as
    /// the minstrel makes it, and the food held, the meals and the deaths over the year after, against nought days.
    /// </summary>
    [Fact]
    public void FullOfSong()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder || Environment.GetEnvironmentVariable("ZZ_FULL") is not string lengths)
        {
            return;
        }

        SimConfig config = ShippedConfig.Load() with { MidwinterFire = false, MinstrelComes = false };
        Parallel.ForEach(Environment.GetEnvironmentVariable("ZZ_PICK")!.Split(',').SelectMany(n => lengths.Split(',').Select(d => (Name: n, Days: int.Parse(d)))), x =>
        {
            SimLoop? loop = null;
            foreach (string save in Directory.GetFiles(Path.Combine(folder, x.Name), "*.save"))
            {
                SimLoop one = SaveFile.Open(save, config).Loop!;
                loop = loop is null || one.World.Tick > loop.World.Tick ? one : loop;
            }

            SimWorld w = loop!.World;
            int year = w.Config.TicksPerYear;
            loop.Step(year - (int)(w.Tick % (ulong)year) + (10 * w.Config.TicksPerDay));
            if (x.Days > 0)
            {
                w.Minstrel = new Minstrel { DrawnById = 1, DrawnByName = "Smith", DrawnBySkill = 1, DrawnYear = 1, NextYear = 9999, NotHungryUntil = w.Tick + (ulong)(x.Days * w.Config.TicksPerDay) - 1UL };
            }

            int people = w.Population, food = w.FoodTheVillageHolds(), dead = w.Villagers.Count(v => !v.Alive), meals = 0;
            string held = string.Empty;
            for (int t = 1; t <= year; t++)
            {
                loop.StepOnce();
                meals += w.Villagers.Count(v => v.Alive && v.JustAte);
                if (t % w.Config.TicksPerSeason == 0)
                {
                    held += $" {w.FoodTheVillageHolds()}";
                }
            }

            lock (_o)
            {
                _o.WriteLine($"ZZF {x.Name} days={x.Days} {w.Clock} people {people}->{w.Population} food {food} each season{held} meals {meals} died {w.Villagers.Count(v => !v.Alive) - dead}");
            }
        });
    }

    /// <summary>ZZ_HUM=Fisher: that trade's tune hummed the whole run, to see what a tenth is worth where the trade is busy.</summary>
    private static void HumAllYear(SimWorld w, JobKind trade)
    {
        int skill = w.Config.Skills.First(s => s.GrownBy == trade).Id;
        w.Minstrel ??= new Minstrel { DrawnById = 1, DrawnByName = "Smith", DrawnBySkill = skill, DrawnYear = 1, NextYear = 9999 };
        w.Minstrel.NextYear = 9999;
        w.Songs.Add(new SungSong { Key = "zz", Kind = SongKind.LongYears, Year = 1, Skill = skill, Title = "zz", Lines = new[] { "zz" } });
        w.Minstrel.Humming = w.Songs.Count - 1;
        w.Minstrel.HummedUntil = ulong.MaxValue;
    }

    private static Dictionary<JobKind, int> MadeByTrade(SimWorld w) =>
        w.Workplaces.Where(p => !p.IsSite).GroupBy(p => p.Kind).ToDictionary(g => g.Key, g => g.Sum(p => p.MadeEver.Values.Sum()));
}

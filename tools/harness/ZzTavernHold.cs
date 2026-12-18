using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ MEASUREMENT HARNESS (Joe's Ravenscar queue, item 4: the tavern's hold on seed 9) — kept in tools/harness/, COPIED into
// tests/Kith.Sim.Tests/ to run and DELETED from there before any commit (D420). The pose is `TavernTests.ASettledValley`'s,
// restated (it is private): the fixture valley, barley known, a tavern by the founding, its ale topped to 40 a season, health
// off, ZZ_YEARS (15) — with the comfort and without.
//
// Per seed (ZZ_SEEDS, "9"), per arm:
//   ZZH  — the guard's sums: adult-seasons comforted, adult-seasons thinking of leaving, evenings;
//   ZZC  — every adult-season read UNSETTLED (weight at or over the line after any easing), by the causes held, and whether an
//          evening was had: the comfort was missed (no evening) or spent (an evening, still over the line);
//   ZZK  — the same for the adult-seasons THINKING of leaving (the guard's count);
//   ZZY  — year by year: alive, thinking, households with a dry jar season, fire-out households, cold-winter adults, firewood
//          and water held at home, wells standing.
// Copy in; `ZZ_SEEDS=9 dotnet test tests/Kith.Sim.Tests -c Release --filter ZzTavernHold --logger "console;verbosity=detailed"`; delete.
public sealed class ZzTavernHold
{
    private readonly ITestOutputHelper _o;

    public ZzTavernHold(ITestOutputHelper o) => _o = o;

    public static IEnumerable<object[]> Seeds()
    {
        string seeds = Environment.GetEnvironmentVariable("ZZ_SEEDS") ?? "9";
        foreach (string s in seeds.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            yield return new object[] { ulong.Parse(s.Trim(), System.Globalization.CultureInfo.InvariantCulture) };
        }
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Measure(ulong seed)
    {
        foreach (bool comforts in new[] { true, false })
        {
            Run(seed, comforts);
        }
    }

    private static string Names(int causes)
    {
        var names = new List<string>();
        foreach (ContentmentCause c in Enum.GetValues<ContentmentCause>())
        {
            if ((causes & (1 << (int)c)) != 0)
            {
                names.Add(c.ToString());
            }
        }

        return names.Count == 0 ? "-" : string.Join("+", names);
    }

    private void Run(ulong seed, bool comforts)
    {
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "15", System.Globalization.CultureInfo.InvariantCulture);
        SimConfig shared = VillageFixtures.Village with { HealthPlainPercent = 0 };
        SimConfig config = comforts ? shared : shared with { ContentmentComforts = Array.Empty<ContentmentComfortRow>() };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink(), seed);
        SimWorld world = loop.World;
        world.BarleyLearned = true;
        Workplace tavern = TavernTests.RaiseATavernNearTheFounding(world) ?? throw new InvalidOperationException("no tavern");
        string arm = comforts ? "on " : "off";

        int comforted = 0, thinking = 0;
        var wentAt = new HashSet<(int, int)>();
        var unsettled = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var thinkers = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int yDry = 0, yFire = 0, yCold = 0, yThink = 0;
        var perEvenings = new Dictionary<int, int>();
        var perThinking = new Dictionary<int, int>();
        var perUnsettled = new Dictionary<int, int>();
        var perOutOfReach = new Dictionary<int, int>();
        var perKeeper = new Dictionary<int, int>();
        var perAdult = new Dictionary<int, int>();
        for (int season = 0; season < years * 4; season++)
        {
            if (tavern.Store[Goods.Ale] < 40)
            {
                tavern.Store.Add(Goods.Ale, 40 - tavern.Store[Goods.Ale]);
            }

            var evenings = new Dictionary<int, int>();
            for (int tick = 0; tick < config.TicksPerSeason; tick++)
            {
                // The season's evenings, read before the read clears them (the read is on the last tick's step).
                foreach (Villager v in world.Villagers)
                {
                    if (v.TavernEveningsThisSeason > 0)
                    {
                        evenings[v.Id] = v.TavernEveningsThisSeason;
                    }
                }

                loop.StepOnce();
                foreach (Villager v in world.Villagers)
                {
                    if (v.LastTavernDay > 0)
                    {
                        wentAt.Add((v.Id, v.LastTavernDay));
                    }
                }
            }

            foreach (Villager v in world.Villagers)
            {
                if (!v.Alive || !v.CanWork)
                {
                    continue;
                }

                int n = 0;
                for (int b = v.ContentmentCauses; b != 0; b &= b - 1)
                {
                    n++;
                }

                bool went = evenings.ContainsKey(v.Id) || v.ContentmentComforts != 0;
                string who = v.WorkplaceId == tavern.Id ? "the keeper" : world.TavernWithinReachOf(v) is null ? "out of reach" : "within reach";
                string key = $"{who,-12} | {n} causes {Names(v.ContentmentCauses)} | {(went ? "an evening" : "no evening")}";
                bool isUnsettled = v.SeasonsUnsettled > 0;
                if (isUnsettled)
                {
                    unsettled[key] = unsettled.GetValueOrDefault(key) + 1;
                }

                perAdult[v.Id] = perAdult.GetValueOrDefault(v.Id) + 1;
                if (evenings.TryGetValue(v.Id, out int ev))
                {
                    perEvenings[v.Id] = perEvenings.GetValueOrDefault(v.Id) + ev;
                }

                if (isUnsettled)
                {
                    perUnsettled[v.Id] = perUnsettled.GetValueOrDefault(v.Id) + 1;
                }

                if (world.TavernWithinReachOf(v) is null)
                {
                    perOutOfReach[v.Id] = perOutOfReach.GetValueOrDefault(v.Id) + 1;
                }

                if (v.WorkplaceId == tavern.Id)
                {
                    perKeeper[v.Id] = perKeeper.GetValueOrDefault(v.Id) + 1;
                }

                if (v.SeasonsUnsettled >= config.ContentmentThinkingOfLeavingSeasons)
                {
                    perThinking[v.Id] = perThinking.GetValueOrDefault(v.Id) + 1;
                    thinkers[key] = thinkers.GetValueOrDefault(key) + 1;
                    yThink++;
                }

                if ((v.ContentmentCauses & (1 << (int)ContentmentCause.DryJar)) != 0)
                {
                    yDry++;
                }

                if ((v.ContentmentCauses & (1 << (int)ContentmentCause.FireOut)) != 0)
                {
                    yFire++;
                }

                if ((v.ContentmentCauses & (1 << (int)ContentmentCause.ColdWinter)) != 0)
                {
                    yCold++;
                }
            }

            comforted += world.Villagers.Count(v => v.ContentmentComforts != 0);
            thinking += world.Villagers.Count(v => v.Alive && v.SeasonsUnsettled >= config.ContentmentThinkingOfLeavingSeasons);

            if (season % 4 == 3)
            {
                int alive = world.Villagers.Count(v => v.Alive);
                int adults = world.Villagers.Count(v => v.Alive && v.CanWork);
                int homes = world.Households.Count(h => h.HasHome);
                int firewood = world.Households.Where(h => h.HasHome).Sum(h => h.Stockpile.Firewood);
                int water = world.Households.Where(h => h.HasHome).Sum(h => h.Water);
                int wells = world.Wells.Count;
                var jobs = world.Workplaces.Where(w => !w.IsSite).GroupBy(w => w.Kind).OrderBy(g => g.Key)
                    .Select(g => $"{g.Key}:{g.Count()}/{g.Sum(w => w.WorkerIds.Count)}");
                _o.WriteLine($"ZZY {seed} {arm} Y{season / 4 + 1,2} alive {alive,2} adults {adults,2} homes {homes,2} | adult-seasons this year: "
                    + $"thinking {yThink,2} dryjar {yDry,2} fireout {yFire,2} cold {yCold,2} | at home now: firewood {firewood,3} water {water,3} wells {wells} | {string.Join(" ", jobs)}");
                (yDry, yFire, yCold, yThink) = (0, 0, 0, 0);
            }
        }

        _o.WriteLine($"ZZH {seed} {arm} comforted {comforted} thinking {thinking} evenings {wentAt.Count}");
        foreach ((string k, int n) in unsettled)
        {
            _o.WriteLine($"ZZC {seed} {arm} {n,4}  {k}");
        }

        foreach ((string k, int n) in thinkers)
        {
            _o.WriteLine($"ZZK {seed} {arm} {n,4}  {k}");
        }

        // ZZP — every adult: adult-seasons, of them unsettled, thinking, out of the tavern's reach, keeping it; evenings had.
        foreach ((int id, int seasons) in perAdult.OrderBy(p => p.Key))
        {
            Villager v = world.FindVillager(id)!;
            Household h = world.FindHousehold(v.HouseholdId)!;
            string walk = h.HomeTile is GridPos home ? $"{home} (tavern {tavern.Tile}, reach {(world.TavernWithinReachOf(v) is null ? "no" : "yes")})" : "-";
            _o.WriteLine($"ZZP {seed} {arm} #{id,3} hh {h.Id,2} {v.Name,-22} seasons {seasons,2} unsettled {perUnsettled.GetValueOrDefault(id),2} "
                + $"thinking {perThinking.GetValueOrDefault(id),2} outOfReach {perOutOfReach.GetValueOrDefault(id),2} keeper {perKeeper.GetValueOrDefault(id),2} "
                + $"evenings {perEvenings.GetValueOrDefault(id),3} | walk home→tavern now {walk} | job now {world.Workplaces.FirstOrDefault(w => w.Id == v.WorkplaceId)?.Kind.ToString() ?? "-"} {(v.Alive ? "" : "dead")}");
        }
    }
}

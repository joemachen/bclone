using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ W12's SECOND MEASUREMENT (`specs/gifts.md §4`, D1114) — the tier-2 conditions Joe picked (F-A, R-A). Kept in tools/harness/,
// COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420). Over ZZ_SAVES (a COPY of his saves):
//  ZZG — every save, never stepped: the year, the most ever alive, the hall, the walk in tiles between the hall, the nearest
//        market and the nearest tavern (each pair, and the widest), homes with a well in reach of all homes, the best miner's
//        progress toward mastery (per cent) and whether any living miner is a master, iron out of the ground (ZzShiningRock's
//        reading).
//  ZZP — the newest save of each folder with a mine, stepped ZZ_YEARS (10) on: a line a year with the best living miner's
//        progress, masters, and how many hands worked the mine.
//   cp tools/harness/ZzGifts.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzGifts --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzGifts.cs
public sealed class ZzGifts
{
    private readonly ITestOutputHelper _o;

    public ZzGifts(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Read()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        int years = int.TryParse(Environment.GetEnvironmentVariable("ZZ_YEARS"), out int y) ? y : 10;
        foreach (string dir in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.Ordinal))
        {
            string name = Path.GetFileName(dir);
            SimLoop? stepping = null;
            foreach (string save in Directory.GetFiles(dir, "*.save").OrderBy(File.GetLastWriteTimeUtc))
            {
                SimLoop? loop = Open(save);
                if (loop is null)
                {
                    continue;
                }

                SimWorld w = loop.World;
                (int pct, int masters, int hands) = Miners(w);
                _o.WriteLine($"ZZG {name} {Path.GetFileNameWithoutExtension(save)} y{w.Clock.Year} pop {w.Population} most {w.MostEverAlive} "
                    + $"hall {(w.TownHall is null ? 0 : 1)} {Square(w)} wells {WellsReach(w)} miner {pct} masters {masters} hands {hands} "
                    + $"iron {Math.Max(w.IronEverDug, w.InStores(Goods.Iron) + 4 * w.IronToolsEverForged)}");
                if (w.Workplaces.Any(p => p.Kind == JobKind.Miner))
                {
                    stepping = loop;
                }
            }

            if (stepping is not null)
            {
                Step(stepping, name, years);
            }
        }
    }

    private static SimLoop? Open(string save)
    {
        try
        {
            return SaveFile.Open(save, ShippedConfig.Load()).Loop;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static int Walk(SimWorld w, GridPos a, GridPos b)
    {
        int cost = w.TravelCost.Cost(a, b);
        return cost == TravelCostField.Unreachable ? -1 : cost / TravelCostField.BaseTileCost;
    }

    /// <summary>hall–market, hall–tavern, market–tavern walks (nearest of each kind), and the widest; -1 missing.</summary>
    private static string Square(SimWorld w)
    {
        var markets = w.StoreBuildings.Where(s => s.Kind == StoreKind.Market).Select(s => s.Tile).ToList();
        var taverns = w.Workplaces.Where(p => p.Kind == JobKind.TavernKeeper).Select(p => p.Tile).ToList();
        int hm = -1, ht = -1, mt = -1;
        if (w.TownHall is TownHall hall)
        {
            hm = Best(markets.Select(m => Walk(w, hall.Tile, m)));
            ht = Best(taverns.Select(t => Walk(w, hall.Tile, t)));
        }

        mt = Best(markets.SelectMany(m => taverns.Select(t => Walk(w, m, t))));
        int widest = hm < 0 || ht < 0 || mt < 0 ? -1 : Math.Max(hm, Math.Max(ht, mt));
        return $"markets {markets.Count} taverns {taverns.Count} hm {hm} ht {ht} mt {mt} span {widest}";
    }

    private static int Best(IEnumerable<int> walks)
    {
        int best = -1;
        foreach (int walk in walks)
        {
            if (walk >= 0 && (best < 0 || walk < best))
            {
                best = walk;
            }
        }

        return best;
    }

    private static string WellsReach(SimWorld w)
    {
        int homes = 0, reached = 0;
        foreach (Household h in w.Households)
        {
            if (w.LivingMembersOf(h) == 0 || h.HomeTile is not GridPos home)
            {
                continue;
            }

            homes++;
            if (w.NearestWell(home, out _) is not null)
            {
                reached++;
            }
        }

        return $"{reached}/{homes}";
    }

    private static (int Pct, int Masters, int Hands) Miners(SimWorld w)
    {
        if (w.SkillGrownBy(JobKind.Miner) is not SkillRow skill)
        {
            return (-1, 0, 0);
        }

        int mastery = w.Config.MasteryWorkFor(skill);
        int best = 0, masters = 0, hands = 0;
        foreach (Villager v in w.Villagers)
        {
            if (!v.Alive)
            {
                continue;
            }

            if (w.Workplaces.Any(p => p.Id == v.WorkplaceId && p.Kind == JobKind.Miner))
            {
                hands++;
            }

            if (v.FindProgressIn(skill.Id) is SkillProgress progress)
            {
                if (progress.Mastered)
                {
                    masters++;
                    best = 100;
                }
                else if (mastery > 0)
                {
                    best = Math.Max(best, (int)((long)progress.Work * 100 / mastery));
                }
            }
        }

        return (best, masters, hands);
    }

    private void Step(SimLoop loop, string name, int years)
    {
        SimWorld w = loop.World;
        for (int i = 0; i < years; i++)
        {
            loop.Step(w.Config.TicksPerYear);
            (int pct, int masters, int hands) = Miners(w);
            _o.WriteLine($"ZZP {name} y{w.Clock.Year} miner {pct} masters {masters} hands {hands} pop {w.Population}");
        }
    }
}

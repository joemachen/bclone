using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ W12's MEASUREMENT (`specs/gifts.md §8`) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED
// from there (D420). Two readings over ZZ_SAVES (a COPY of Joe's saves):
//  ZZS — every save of every folder, never stepped: the year, the living, iron dug by hand (IronEverDug), iron in the stores,
//        iron tools forged, mines and smithies standing, the hall, wells, homes. Iron a mine digs is tallied nowhere, so
//        this is the hand count and the stock, not the mine's.
//  ZZM — the newest save of each folder with a mine standing, stepped ZZ_YEARS (5) on: iron the mine's hands dug, counted
//        as the rise in what a villager carries over a tick they began Mining; one line a year.
//   cp tools/harness/ZzShiningRock.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzShiningRock --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzShiningRock.cs
public sealed class ZzShiningRock
{
    private readonly ITestOutputHelper _o;

    public ZzShiningRock(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Read()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        int years = int.TryParse(Environment.GetEnvironmentVariable("ZZ_YEARS"), out int y) ? y : 5;
        foreach (string dir in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.Ordinal))
        {
            string[] saves = Directory.GetFiles(dir, "*.save").OrderBy(File.GetLastWriteTimeUtc).ToArray();
            SimLoop? newestWithAMine = null;
            string name = Path.GetFileName(dir);
            foreach (string save in saves)
            {
                SimLoop? loop = Open(save, name);
                if (loop is null)
                {
                    continue;
                }

                SimWorld w = loop.World;
                int mines = w.Workplaces.Count(p => p.Kind == JobKind.Miner);
                int smithies = w.Workplaces.Count(p => p.Kind == JobKind.Smith);
                int wells = w.Wells.Count;
                _o.WriteLine($"ZZS {name} {Path.GetFileNameWithoutExtension(save)} y{w.Clock.Year} pop {w.Population} "
                    + $"hand {w.IronEverDug} stores {w.InStores(Goods.Iron)} irontools {w.IronToolsEverForged} mines {mines} "
                    + $"smithies {smithies} hall {(w.TownHall is null ? 0 : 1)} wells {wells} homes {w.Households.Count(h => h.HomeTile is not null)} "
                    + $"stone {w.StoneEverDug}");
                if (mines > 0)
                {
                    newestWithAMine = loop;
                }
            }

            if (newestWithAMine is SimLoop stepping)
            {
                Step(stepping, name, years);
            }
        }
    }

    private SimLoop? Open(string save, string name)
    {
        try
        {
            SaveOpened opened = SaveFile.Open(save, ShippedConfig.Load());
            if (opened.Loop is SimLoop loop)
            {
                return loop;
            }

            _o.WriteLine($"ZZX {name} {Path.GetFileName(save)} refused");
        }
        catch (Exception e)
        {
            _o.WriteLine($"ZZX {name} {Path.GetFileName(save)} threw {e.GetType().Name}");
        }

        return null;
    }

    private void Step(SimLoop loop, string name, int years)
    {
        SimWorld w = loop.World;
        int startYear = w.Clock.Year;
        int handAtStart = w.IronEverDug;
        var wasMining = new Dictionary<Villager, int>();
        long mined = 0, minedThisYear = 0;
        int year = startYear;
        int ticks = w.Config.TicksPerYear * years;
        for (int t = 0; t < ticks; t++)
        {
            wasMining.Clear();
            foreach (Villager v in w.Villagers)
            {
                if (v.Alive && v.State == VillagerState.Mining)
                {
                    wasMining[v] = v.Carried[Goods.Iron];
                }
            }

            loop.Step(1);
            foreach ((Villager v, int before) in wasMining)
            {
                int rise = v.Carried[Goods.Iron] - before;
                if (rise > 0)
                {
                    mined += rise;
                    minedThisYear += rise;
                }
            }

            if (w.Clock.Year != year)
            {
                _o.WriteLine($"ZZM {name} y{year} mined {minedThisYear} miners {w.Villagers.Count(v => v.Alive && w.Workplaces.Any(p => p.Id == v.WorkplaceId && p.Kind == JobKind.Miner))} "
                    + $"mines {w.Workplaces.Count(p => p.Kind == JobKind.Miner)} pop {w.Population}");
                minedThisYear = 0;
                year = w.Clock.Year;
            }
        }

        _o.WriteLine($"ZZT {name} from y{startYear} {years}y mined {mined} hand {w.IronEverDug - handAtStart}");
    }
}

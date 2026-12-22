using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ `specs/trade-economy.md §8`'s measurement (D1363) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED (D420).
// On a folder of COPIES of Joe's saves with a post (ZZ_SAVES), each save under two arms, both typed here so an arm cannot move
// with sim.config.json:
//   old — wants forgotten in 8 seasons, offers floored at 50 % (the region as D586 built it);
//   new — wants forgotten in 20 seasons, offers floored at 25 % (the spec's proposal).
// The orders are a village selling hard: the post holds all the firewood it can spare (N far above the winter guard), every good a
// neighbour makes is bought up to 200, and four head of cattle. Run ZZ_YEARS (30) on. Lines:
//   ZZD <arm> <save> y<year> <season> <town> docked: firewood offer <o> (held <h> / size <s>) -> after the day <o'> (held <h'>)
//   ZZY <arm> <save> y<year> <town> firewood held <h> / <s>, offer <o>   (each spring, every town that wants firewood)
//   ZZE <arm> <save> boats <n> guard-days <d> cold <c> starved <s> alive <a0> -> <a1> lowest-offer <min> (good, town)
//   cp tools/harness/ZzTradeMemory.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<folder> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzTradeMemory --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzTradeMemory.cs
public sealed class ZzTradeMemory
{
    private readonly ITestOutputHelper _o;

    public ZzTradeMemory(ITestOutputHelper o) => _o = o;

    public static IEnumerable<object[]> Arms()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            yield break;
        }

        foreach (string path in Directory.GetFiles(folder, "*.save").OrderBy(p => p, StringComparer.Ordinal))
        {
            yield return new object[] { path, "old" };
            yield return new object[] { path, "new" };
        }
    }

    [Theory]
    [MemberData(nameof(Arms))]
    public void Run(string path, string arm)
    {
        SimConfig shipped = ShippedConfig.Load();
        SimConfig config = arm == "old"
            ? shipped with { RegionWantsSeasonsToForget = 8, TradeOfferFloorPercent = 50 }
            : shipped with { RegionWantsSeasonsToForget = 20, TradeOfferFloorPercent = 25 };
        SaveOpened opened = SaveFile.Open(path, config, new Kith.Sim.Logging.InMemoryLogSink());
        Assert.True(opened.Loop is not null, opened.Detail);
        SimLoop loop = opened.Loop!;
        SimWorld w = loop.World;
        string save = Path.GetFileNameWithoutExtension(path);
        int years = int.TryParse(Environment.GetEnvironmentVariable("ZZ_YEARS"), out int y) ? y : 30;

        w.TradeKeep.Set(Goods.Firewood, 100_000);
        foreach (NeighbourRow row in w.Config.Neighbours)
        {
            foreach (MaterialCost made in row.Makes)
            {
                if (made.Goods != Goods.Firewood)
                {
                    w.TradeKeep.Set(made.Goods, null);
                    w.TradeBuy.Set(made.Goods, 200);
                }
            }
        }

        w.SetTradeBuyHead(4);

        int Cold() => w.Villagers.Count(v => !v.Alive && v.CauseOfDeath == CauseOfDeath.Cold);
        int Starved() => w.Villagers.Count(v => !v.Alive && v.CauseOfDeath == CauseOfDeath.Starvation);
        int cold0 = Cold(), starved0 = Starved(), alive0 = w.Population;

        var wanting = Enumerable.Range(0, w.Config.Neighbours.Count)
            .Where(n => w.Config.Neighbours[n].Wants.Any(m => m.Goods == Goods.Firewood)).ToList();
        int SizeOf(int n) => w.Config.Neighbours[n].Wants.First(m => m.Goods == Goods.Firewood).Amount;
        string Offer(int n) => w.OfferOf(n, Goods.Firewood)?.ToString() ?? "-";

        int boats = 0, guardDays = 0, lowest = int.MaxValue;
        string lowestOf = "-";
        bool wasDocked = w.BoatIsDocked;
        int dockedTown = -1;
        string before = string.Empty;
        ulong end = w.Tick + ((ulong)w.Config.TicksPerYear * (ulong)years);
        while (w.Tick < end)
        {
            // The offer as the boat comes in: read the tick before it docks, when it is sailing in to its tie-up.
            if (!w.BoatIsDocked && w.Boat is { } coming && w.Tick + 1 >= coming.DocksAtTick && wanting.Contains(coming.NeighbourId))
            {
                before = $"firewood offer {Offer(coming.NeighbourId)} (held {w.NeighbourStocks[coming.NeighbourId].Held[(int)Goods.Firewood]} / size {SizeOf(coming.NeighbourId)})";
            }

            loop.StepOnce();

            if (w.BoatIsDocked && !wasDocked && w.Boat is { } boat)
            {
                boats++;
                dockedTown = boat.NeighbourId;
            }

            if (!w.BoatIsDocked && wasDocked && dockedTown >= 0 && wanting.Contains(dockedTown))
            {
                _o.WriteLine($"ZZD {arm} {save} {w.Clock.SeasonAndYear().Replace(" ", string.Empty)} {w.NeighbourName(dockedTown)} docked: {before} -> "
                    + $"after the visit {Offer(dockedTown)} (held {w.NeighbourStocks[dockedTown].Held[(int)Goods.Firewood]})");
            }

            wasDocked = w.BoatIsDocked;

            if (w.Tick % (ulong)w.Config.TicksPerDay == 0 && w.TheOpenPost() is StoreBuilding post && w.SayWhyThePostIsShort(Goods.Firewood, post) is not null)
            {
                guardDays++;
            }

            if (w.Tick % (ulong)w.Config.TicksPerYear == 0)
            {
                foreach (int n in wanting)
                {
                    _o.WriteLine($"ZZY {arm} {save} y{w.Clock.Year} {w.NeighbourName(n)} firewood held {w.NeighbourStocks[n].Held[(int)Goods.Firewood]} / {SizeOf(n)}, offer {Offer(n)}");
                }

                for (int n = 0; n < w.Config.Neighbours.Count; n++)
                {
                    foreach (MaterialCost wanted in w.Config.Neighbours[n].Wants)
                    {
                        if (w.OfferOf(n, wanted.Goods) is int o && o < lowest)
                        {
                            lowest = o;
                            lowestOf = $"{wanted.Goods} at {w.NeighbourName(n)}";
                        }
                    }
                }
            }
        }

        _o.WriteLine($"ZZE {arm} {save} boats {boats} guard-days {guardDays} cold {Cold() - cold0} starved {Starved() - starved0} "
            + $"alive {alive0} -> {w.Population} lowest-offer {lowest} ({lowestOf})");
    }
}

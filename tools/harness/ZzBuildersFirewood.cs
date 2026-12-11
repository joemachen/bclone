using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1133's MEASUREMENT — Joe's Thornfield: the woodcutter's hut waits on stone while the houses go up, and a finished hut
// waits up to fifteen days for a worker. Kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from
// there before any commit.
//
//   cp tools/harness/ZzBuildersFirewood.cs tests/Kith.Sim.Tests/
//   dotnet test tests/Kith.Sim.Tests -c Release --filter ZzBuildersFirewood --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzBuildersFirewood.cs
//
// An arm is `<prices>-<staff>-<seam>`: prices `base` (as shipped before D1134: the hut 9, cabins free), `wc0` (the woodcutter's
// hut no stone), `wc0h6` (and every cabin 6 stone — Joe's first call), `final` (as shipped since D1134: and the founders' two
// free); staff `on` only — D1133's `off` arms ran on a temporary switch, deleted before the commit (to measure it off again,
// put `false &&` in front of `world.AWorkplaceJustStoodEmpty()` in `LabourSystem` and restore it after); seam `t0` (ColdStartTests'
// opening, four rock tiles painted at the founding), `late` (painted on Day 20 of summer, Joe's Thornfield) or `none`.
// ZZ_ARMS and ZZ_SEEDS narrow it; ZZ_YEARS is how long (10). One ZZB line a run.
public sealed class ZzBuildersFirewood
{
    private readonly ITestOutputHelper _o;

    public ZzBuildersFirewood(ITestOutputHelper o) => _o = o;

    [Theory]
    [MemberData(nameof(Runs))]
    public void Measure(string arm, ulong seed)
    {
        string[] parts = arm.Split('-');
        SimConfig shipped = ShippedConfig.Load();
        SimConfig config = parts[0] switch
        {
            "base" => shipped with { WoodcutterHutStone = 9, HomeStone = 0 },
            "wc0" => shipped with { WoodcutterHutStone = 0, HomeStone = 0 },
            "wc0h6" => shipped with { WoodcutterHutStone = 0, HomeStone = 6, FoundersHomesFree = false },
            "final" => shipped with { WoodcutterHutStone = 0, HomeStone = 6, FoundersHomesFree = true },
            _ => throw new ArgumentException(arm),
        } with { Seed = seed };
        Assert.Equal("on", parts[1]);
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "10", System.Globalization.CultureInfo.InvariantCulture);

        SimLoop loop = SimFactory.CreatePhase0(config, new Kith.Sim.Logging.InMemoryLogSink());
        SimWorld world = loop.World;
        var limits = shipped.StartingStockLimits;
        for (int id = 0; id < world.GoodsCatalog.Count; id++)
        {
            if (limits.TryGetValue(world.GoodsCatalog[id].Name, out int limit))
            {
                world.SetStockLimit((Goods)id, limit);
            }
        }

        ColdStartTests.PlayTheOpening(world, paintASeam: parts[2] == "t0");
        int perYear = config.TicksPerYear, perSeason = config.TicksPerSeason;
        int lateAt = perSeason + 20 * config.TicksPerDay;

        int hutStood = -1, firstSplit = -1, firstHouse = -1;
        string atWinter = "?";
        int aliveY1 = -1, aliveY5 = -1;
        for (int t = 0; t < perYear * years; t++)
        {
            if (parts[2] == "late" && t == lateAt)
            {
                ColdStartTests.PaintTheNearestSeam(world);
            }

            loop.StepOnce();
            int now = (int)world.Tick;
            if (hutStood < 0 && world.Workplaces.Any(w => w.Kind == JobKind.Woodcutter && !w.IsSite))
            {
                hutStood = now;
            }

            if (firstHouse < 0 && world.Households.Any(h => h.HasHome))
            {
                firstHouse = now;
            }

            if (firstSplit < 0 && world.LogsEverSplit > 0)
            {
                firstSplit = now;
            }

            if (now == perYear - perSeason)
            {
                atWinter = $"{world.Households.Count(h => world.LivingMembersOf(h) > 0 && h.HasHome)}/{world.Households.Count(h => world.LivingMembersOf(h) > 0)}";
            }

            if (now == perYear)
            {
                aliveY1 = world.Population;
            }

            if (now == perYear * 5)
            {
                aliveY5 = world.Population;
            }
        }

        int Died(CauseOfDeath cause, int fromYear, int toYear) => world.Villagers.Count(v => !v.Alive && v.CauseOfDeath == cause
            && v.DiedAtTick is ulong at && at >= (ulong)(perYear * (fromYear - 1)) && at < (ulong)(perYear * toYear));
        int living = world.Households.Count(h => world.LivingMembersOf(h) > 0);
        int roofless = world.Households.Count(h => world.LivingMembersOf(h) > 0 && !h.HasHome);
        int stone = world.StoreBuildings.Sum(s => s.Store[Goods.Stone]);
        int sitesWaiting = world.Workplaces.Count(w => w.IsSite);
        _o.WriteLine($"ZZB {arm} {seed} hut {hutStood} house {firstHouse} split {firstSplit} housed@w1 {atWinter} "
            + $"coldY1 {Died(CauseOfDeath.Cold, 1, 1)} cold {Died(CauseOfDeath.Cold, 1, years)} starved {Died(CauseOfDeath.Starvation, 1, years)} "
            + $"aliveY1 {aliveY1} aliveY5 {aliveY5} alive {world.Population} roofless {roofless}/{living} stone {stone} sites {sitesWaiting} dug {world.StoneEverDug}");
    }

    public static IEnumerable<object[]> Runs()
    {
        string[] arms = (Environment.GetEnvironmentVariable("ZZ_ARMS")
            ?? "wc0-on-t0,wc0-on-late,wc0-on-none,wc0h6-on-t0,wc0h6-on-late,wc0h6-on-none,final-on-t0,final-on-late,final-on-none").Split(',');
        foreach (string arm in arms)
        {
            IEnumerable<ulong> seeds = Environment.GetEnvironmentVariable("ZZ_SEEDS") is string zs
                ? zs.Split(',').Select(ulong.Parse)
                : Enumerable.Range(1, 16).Select(x => (ulong)x).Append(12345UL);
            foreach (ulong s in seeds)
            {
                yield return new object[] { arm, s };
            }
        }
    }
}

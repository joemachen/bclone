using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1059's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). `warm-clothing.md §12.6` step 2: the shearing out where each sheep grazes costs the walk — on COPIES of Joe's
// saves with sheep, does the hay still come in and the flock still winter? Run the same file on the tree before (8a4d2d59) and after.
//
// ZZ_SAVES: a `;`-list of save files (copies). Each is stepped to the next summer's first day, then through summer, autumn and
// winter to the next spring. One ZZS line a sheep barn: hands, head at summer, the day the flock was shorn (0 = not), the hay in
// the barn's store at autumn's first day and at spring's, head at spring, sheep starved (log lines), villagers lost.
public sealed class ZzShearField
{
    private const int Sheep = 1;
    private readonly ITestOutputHelper _o;

    public ZzShearField(ITestOutputHelper o) => _o = o;

    public static IEnumerable<object[]> Saves() =>
        (Environment.GetEnvironmentVariable("ZZ_SAVES") ?? "none").Split(';').Select(f => new object[] { f });

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string file)
    {
        if (file == "none") { return; }
        SaveOpened opened = SaveFile.Open(file, ShippedConfig.Load());
        SimLoop loop = opened.Loop ?? throw new InvalidOperationException($"refused: {opened.Refusal} / {opened.Detail}");
        SimWorld w = loop.World;
        var barns = w.Workplaces.Where(x => x is { Kind: JobKind.Herdsman, IsSite: false, HerdKind: Sheep, HerdHead: > 0 }).ToList();
        _o.WriteLine($"ZZF {Path.GetFileName(Path.GetDirectoryName(file))}/{Path.GetFileName(file)} Y{w.Clock.Year} {w.Clock.Season} d{w.Clock.DayOfSeason}: {barns.Count} sheep barn(s), {w.Villagers.Count(v => v.Alive)} alive");
        if (barns.Count == 0) { return; }

        int guard = 0;
        while (!(w.Clock.Season == Season.Summer && w.Clock.DayOfSeason == 1) && guard++ < 4 * 400) { loop.StepOnce(); }
        while (w.Clock.Season == Season.Summer && w.Clock.DayOfSeason == 1 && w.Tick % (ulong)w.Config.TicksPerDay != 0UL) { loop.StepOnce(); }

        int alive0 = w.Villagers.Count(v => v.Alive);
        var head0 = barns.ToDictionary(b => b.Id, b => b.HerdHead);
        var shornDay = barns.ToDictionary(b => b.Id, _ => 0);
        var hayAutumn = barns.ToDictionary(b => b.Id, _ => -1);
        while (w.Clock.Season != Season.Spring)
        {
            loop.StepOnce();
            foreach (Workplace b in barns)
            {
                if (w.Clock.Season == Season.Summer && shornDay[b.Id] == 0 && !w.ShearIsOwed(b)) { shornDay[b.Id] = w.Clock.DayOfSeason; }
                if (w.Clock.Season == Season.Fall && hayAutumn[b.Id] < 0) { hayAutumn[b.Id] = w.BarnStoreOf(b)?.Store[Goods.Hay] ?? -2; }
            }
        }

        foreach (Workplace b in barns)
        {
            _o.WriteLine($"ZZS {Path.GetFileName(Path.GetDirectoryName(file))} {b.Name}: hands {b.WorkerIds.Count}, head {head0[b.Id]} at summer, shorn by day {shornDay[b.Id]} ({b.ShornThisYear} shorn), hay {hayAutumn[b.Id]} at autumn, {w.BarnStoreOf(b)?.Store[Goods.Hay] ?? -2} at spring, head {b.HerdHead} at spring, fed {b.HayPutOut}, pasture {w.PastureFor(b)}; villagers {alive0} -> {w.Villagers.Count(v => v.Alive)}");
        }
    }
}

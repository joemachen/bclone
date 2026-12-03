using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1021's PLAY-SAVE MAKER — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any
// commit (D420). Makes Joe two labelled saves to play fire on (`fire-and-blight.md §7` B8): his village from ZZ_SRC (a COPY of a
// save in the last days of a winter before a dry year — `dry-year-hollowmere`), written as it stands to ZZ_DST (a dry spring
// coming, a hearth at risk), and again to ZZ_DST_WELL with a standing well raised beside the hearth the summer's fire will start
// at — raised the game's own way (marked, its materials and its work given, completed), nothing else touched. Then it proves both
// saves on the build, on copies in memory: the warning at the thaw, the at-risk hearths and the card's line, the fire on its day,
// what burnt or was scorched, who was taken in, and the day it was raised again.
//
// ZZ_SRC=<copy>.save ZZ_DST=<saves>/<label>/<label>.save ZZ_DST_WELL=<saves>/<label2>/<label2>.save
//   dotnet test tests/Kith.Sim.Tests -c Release --filter ZzFireSave --logger "console;verbosity=detailed"
public sealed class ZzFireSave
{
    private readonly ITestOutputHelper _o;

    public ZzFireSave(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Make()
    {
        string? src = Environment.GetEnvironmentVariable("ZZ_SRC"), dst = Environment.GetEnvironmentVariable("ZZ_DST");
        string? dstWell = Environment.GetEnvironmentVariable("ZZ_DST_WELL");
        if (src is null || dst is null || dstWell is null) { return; }
        SimConfig config = ShippedConfig.Load();

        // Where the summer's fire will start, read off a copy stepped to it.
        (SaveOpened ahead, SimLoop aheadLoop) = Open(src, config);
        SimWorld a = aheadLoop.World;
        Assert.True(a.Clock.Season == Season.Winter && a.NextDryYear == a.Clock.Year + 1, $"want a winter before a dry year, got {a.Clock} dry {a.NextDryYear}");
        Assert.True(a.FireOn, "fire is off in the data");
        int fireYear = a.NextDryYear;
        while (a.FireDoneFor != fireYear) { aheadLoop.StepOnce(); }
        Assert.True(a.FireMarks.Count > 0, "no fire came that summer — no builder at work?");
        GridPos start = a.FireMarks[0].Site;
        _o.WriteLine($"ZZS ahead: the fire comes {a.Clock} at {start} ({(a.FireMarks[0].Scorched ? "scorched" : "burnt")}, {a.FireMarks.Count} marked)");
        _ = ahead;

        // The save as it stands — a hearth at risk.
        (SaveOpened plain, SimLoop plainLoop) = Open(src, config);
        Write(plain, plainLoop, dst);

        // The same with a well raised beside that hearth.
        (SaveOpened welled, SimLoop wellLoop) = Open(src, config);
        SimWorld w = wellLoop.World;
        Footprint under = Footprint(w, start);
        var tiles = under.CoveredTiles().ToHashSet();
        GridPos at = tiles.SelectMany(t => Enumerable.Range(-2, 5).SelectMany(dy => Enumerable.Range(-2, 5).Select(dx => new GridPos(t.X + dx, t.Y + dy))))
            .Where(t => !tiles.Contains(t)).Distinct().OrderBy(t => Math.Abs(t.X - start.X) + Math.Abs(t.Y - start.Y)).ThenBy(t => t.Y).ThenBy(t => t.X)
            .First(t => w.CanBuildAt(BuildingKind.Well, t).Allowed);
        Assert.True(w.Mark(BuildingKind.Well, at).Allowed);
        Workplace site = w.Workplaces.Last(x => x.Tile == at && x.IsSite);
        ConstructionSite plan = site.Construction!;
        foreach (MaterialCost owed in plan.Recipe.Materials) { plan.Deliver(owed.Goods, owed.Amount); }
        while (!plan.IsFinished) { plan.Work(); }
        w.Complete(site);
        Assert.True(w.IsWatered(start), "the well raised does not water the hearth");
        _o.WriteLine($"ZZS well raised at {at} beside {start}");
        Write(welled, wellLoop, dstWell);

        Prove("plain", dst, config, start);
        Prove("well", dstWell, config, start);
    }

    private static (SaveOpened, SimLoop) Open(string path, SimConfig config)
    {
        SaveOpened opened = SaveFile.Open(path, config);
        return (opened, opened.Loop ?? throw new InvalidOperationException($"refused: {opened.Refusal} / {opened.Detail}"));
    }

    private static Footprint Footprint(SimWorld w, GridPos site) =>
        w.HouseholdAt(site) is Household h && w.HomeFootprintOf(h) is Footprint house ? house
        : w.Workplaces.FirstOrDefault(x => x.Tile == site && !x.IsSite)?.Footprint
        ?? w.StoreBuildings.FirstOrDefault(x => x.Tile == site)?.Footprint
        ?? throw new InvalidOperationException($"nothing stands at {site}");

    private void Write(SaveOpened opened, SimLoop loop, string path)
    {
        var doc = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture), opened.Header.ShareCode);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        SaveFile.Write(path, doc);
        _o.WriteLine($"ZZS wrote {path}: {loop.World.Name} {loop.World.Clock}");
    }

    private void Prove(string label, string path, SimConfig config, GridPos start)
    {
        (_, SimLoop loop) = Open(path, config);
        SimWorld b = loop.World;
        int moments = b.Moments.Count, dead0 = b.Villagers.Count(v => !v.Alive);
        while (b.Clock.Season != Season.Spring) { loop.StepOnce(); }
        loop.Step(config.TicksPerDay);
        Moment told = b.Moments.Skip(moments).First(m => m.Marks.Contains(MomentMark.DryYear));
        _o.WriteLine($"ZZS {label} told {b.Clock}: {told.Body}");
        _o.WriteLine($"ZZS {label} at risk: {b.HearthsAtRisk.Count} hearths; the start {(b.FireAtRisk(start) ? "is" : "is not")} marked; its card: {b.FireLineAt(start) ?? "(nothing)"}");
        int year = b.Clock.Year;
        while (b.FireDoneFor != year) { loop.StepOnce(); }
        Moment fire = b.Moments.Skip(moments).Last(m => m.Marks.Contains(MomentMark.Fire));
        _o.WriteLine($"ZZS {label} fire {b.Clock}: {fire.Title}: {fire.Body}");
        _o.WriteLine($"ZZS {label} marks [{string.Join(", ", b.FireMarks.Select(m => $"{m.Site} {(m.Scorched ? "scorched" : "burnt")}"))}] taken in [{string.Join(", ", b.TakenIn.Select(t => $"{t.Key}->{t.Value}"))}]");
        int days = 0;
        while (b.FireMarks.Count > 0 && days < 2 * config.DaysPerSeason * 4)
        {
            loop.Step(config.TicksPerDay);
            days++;
        }

        _o.WriteLine($"ZZS {label} {(b.FireMarks.Count == 0 ? $"all mended {b.Clock}, {days} days on" : $"still marked after {days} days")}; taken in {b.TakenIn.Count}; dead since the load {b.Villagers.Count(v => !v.Alive) - dead0}");
    }
}

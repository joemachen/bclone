using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1017's PLAY-SAVE MAKER — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any
// commit (D420). Makes Joe a labelled save to play blight on (`fire-and-blight.md §7` A6): his village from ZZ_SRC (a COPY of a
// save) stepped to the last days of an autumn, its farms set one to wheat and one to barley, and a blight due next year — not yet
// told, so he sees the warning come at Winter's first day — written to ZZ_DST. Then it proves the save on the build: loaded back,
// stepped through the winter (the warning, the crop it names) and to the next ripening (what blackened, what stood), on a copy in
// memory — the file written is the one before any of that.
//
// ZZ_SRC=<copy>.save ZZ_DST=<saves>/<label>/<label>.save dotnet test tests/Kith.Sim.Tests -c Release --filter ZzBlightSave
//   --logger "console;verbosity=detailed"
public sealed class ZzBlightSave
{
    private readonly ITestOutputHelper _o;

    public ZzBlightSave(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Make()
    {
        string? src = Environment.GetEnvironmentVariable("ZZ_SRC"), dst = Environment.GetEnvironmentVariable("ZZ_DST");
        if (src is null || dst is null) { return; }
        SimConfig config = ShippedConfig.Load();
        SaveOpened opened = SaveFile.Open(src, config);
        SimLoop loop = opened.Loop ?? throw new InvalidOperationException("refused");
        SimWorld w = loop.World;
        int daysInSeason = config.TicksPerSeason / config.TicksPerDay;
        while (!(w.Clock.Season == Season.Fall && w.Clock.DayOfSeason >= daysInSeason - 3)) { loop.StepOnce(); }

        var farms = w.Workplaces.Where(x => x.Kind == JobKind.Farmer && !x.IsSite).OrderBy(x => x.Id).ToList();
        Assert.True(farms.Count >= 2, "the village needs two farms");
        Assert.True(w.BarleyLearned, "the village must know barley");
        // The crop each farm's own name says, where one does (Joe's Millbrook has a "Barley Farm" and a "Wheat farm").
        Workplace barleyFarm = farms.FirstOrDefault(f => f.Name.Contains("Barley", StringComparison.OrdinalIgnoreCase)) ?? farms[1];
        Workplace wheatFarm = farms.First(f => f != barleyFarm);
        farms = new List<Workplace> { wheatFarm, barleyFarm };
        Assert.True(w.SetGrows(wheatFarm, 1).Allowed);
        Assert.True(w.SetGrows(barleyFarm, 2).Allowed);
        w.NextBlightYear = w.Clock.Year + 1;
        w.BlightToldFor = 0;
        Assert.NotEqual(w.NextDryYear, w.NextBlightYear);
        _o.WriteLine($"ZZS posed {w.Name} {w.Clock}: {farms[0].Name} wheat, {farms[1].Name} barley; blight {w.NextBlightYear}; dry {w.NextDryYear}");

        var doc = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture), opened.Header.ShareCode);
        Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
        SaveFile.Write(dst, doc);

        SaveOpened reopened = SaveFile.Open(dst, config);
        SimLoop back = reopened.Loop ?? throw new InvalidOperationException($"the written save is refused: {reopened.Refusal} / {reopened.Detail}");
        SimWorld b = back.World;
        int moments = b.Moments.Count;
        while (b.Clock.Season != Season.Winter) { back.StepOnce(); }
        back.Step(config.TicksPerDay * 2);
        Moment told = b.Moments.Skip(moments).Single(m => m.Marks.Contains(MomentMark.Blight));
        _o.WriteLine($"ZZS told {b.Clock}: {told.Title}: {told.Body} (crop {b.BlightCrop})");
        foreach (Workplace f in b.Workplaces.Where(x => x.Kind == JobKind.Farmer && !x.IsSite).OrderBy(x => x.Id))
        {
            _o.WriteLine($"ZZS card {f.Name}: {b.BlightLineFor(f)}");
        }

        while (!(b.Clock.Season == Season.Fall && b.Clock.Year == b.NextBlightYear)) { back.StepOnce(); }
        back.Step(config.TicksPerDay);
        _o.WriteLine($"ZZS ripened {b.Clock}: {b.BlightedTiles.Count} blackened, the farms unheeded");
        foreach (Workplace f in b.Workplaces.Where(x => x.Kind == JobKind.Farmer && !x.IsSite).OrderBy(x => x.Id))
        {
            int black = b.BlightedTiles.Count(t => b.Zones.WorkGroundOwner(t) == f.Id);
            int ripe = b.Zones.WorkGroundOf(f.Id).Count(i => b.Map.Tiles[i] == Terrain.Ripe);
            _o.WriteLine($"ZZS farm {f.Name} grows {f.Grows}: {black} blackened, {ripe} ripe standing");
        }
    }
}

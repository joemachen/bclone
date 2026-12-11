using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using System.Text.Json.Nodes;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1126's LABELLED SAVES FOR JOE — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
// Opens ZZ_FROM (a COPY of one of his saves) on today's build — a save from before D1126 begins counting the old at the load
// (`town-hall.md §12.12`) — counts what grows under a building (`gifts.md §14`), steps it ZZ_DAYS days, counts again, and writes
// it, with his save's own view section, as ZZ_DIR/ZZ_NAME/ZZ_NAME.save. One ZZO line: what the People chart and the ground show.
//   cp tools/harness/ZzOldSaves.cs tests/Kith.Sim.Tests/
//   ZZ_FROM=<save> ZZ_DIR=<saves folder> ZZ_NAME=old-line-ashbourne ZZ_DAYS=480 dotnet test tests/Kith.Sim.Tests -c Release --filter ZzOldSaves --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzOldSaves.cs
public sealed class ZzOldSaves
{
    private readonly ITestOutputHelper _o;

    public ZzOldSaves(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Write()
    {
        if (Environment.GetEnvironmentVariable("ZZ_FROM") is not string from
            || Environment.GetEnvironmentVariable("ZZ_DIR") is not string dir
            || Environment.GetEnvironmentVariable("ZZ_NAME") is not string name)
        {
            return;
        }

        int days = int.Parse(Environment.GetEnvironmentVariable("ZZ_DAYS") ?? "480", System.Globalization.CultureInfo.InvariantCulture);
        SaveOpened opened = SaveFile.Open(from, ShippedConfig.Load());
        Assert.True(opened.Loop is not null, opened.Refusal);
        SimLoop loop = opened.Loop!;
        SimWorld w = loop.World;
        string before = UnderARoof(w);
        string loadedAt = w.Clock.ToString();
        ulong until = w.Tick + (ulong)(days * w.Config.TicksPerDay);
        while (w.Tick < until && loop.Fault is null)
        {
            loop.StepOnce();
        }

        Assert.Null(loop.Fault);
        JsonObject document = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm"), opened.Header.ShareCode);
        if (opened.View is JsonObject view)
        {
            document["view"] = view.DeepClone();
        }

        string to = Path.Combine(dir, name, $"{name}.save");
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        SaveFile.Write(to, document);
        Assert.NotNull(SaveFile.Open(to, ShippedConfig.Load()).Loop);

        List<PeopleSample> people = w.PeopleHistory(w.Config.RecordsSampleDays);
        PeopleSample now = people[^1];
        int oldFrom = (int)(w.OldKeptSinceTick / (ulong)w.Config.TicksPerYear) + 1;
        _o.WriteLine($"ZZO {name}: loaded {loadedAt}, saved {w.Clock}; {now.Alive} living, {now.Children} children, {now.Old} old; "
            + $"old kept from Year {oldFrom} ({w.OldSamples.Count} counts: {string.Join(" ", w.OldSamples.Select(o => o.Old))}); "
            + $"food kept from tick {w.RecordsKeptSinceTick}; under a roof at load: {before}; now: {UnderARoof(w)}");
    }

    /// <summary>Foresters' ground, saplings and trees under anything standing — what D1126 stops growing.</summary>
    private static string UnderARoof(SimWorld w)
    {
        int ground = 0, saplings = 0, trees = 0;
        for (int y = 0; y < w.Map.Height; y++)
        {
            for (int x = 0; x < w.Map.Width; x++)
            {
                var at = new GridPos(x, y);
                if (!w.SomethingStandsAt(at))
                {
                    continue;
                }

                int owner = w.Zones.WorkGroundOwner(at);
                if (owner != 0 && w.Workplaces.Any(p => p.Id == owner && p.Kind == JobKind.Forester))
                {
                    ground++;
                }

                saplings += w.Map.TerrainAt(at) == Terrain.Sapling ? 1 : 0;
                trees += w.Map.TerrainAt(at) == Terrain.Forest ? 1 : 0;
            }
        }

        return $"{ground} forester's tiles, {saplings} saplings, {trees} trees";
    }
}

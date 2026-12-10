using Kith.Sim.Core;
using Kith.Sim.Persistence;
using System.Text.Json.Nodes;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ W13's LABELLED SAVES FOR JOE (D1123) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
// Opens ZZ_FROM (a COPY of one of his saves, a village with its hall standing) on today's build — so its records begin at the
// load, filled in from what it holds (`town-hall.md §12.7`) — steps it ZZ_DAYS days (the food chart's first samples) and writes
// it, with his save's own view section, as ZZ_DIR/ZZ_NAME/ZZ_NAME.save. One ZZS line: what each tab will show.
//   cp tools/harness/ZzHallSaves.cs tests/Kith.Sim.Tests/
//   ZZ_FROM=<save> ZZ_DIR=<saves folder> ZZ_NAME=w13-records-ashbourne ZZ_DAYS=40 dotnet test tests/Kith.Sim.Tests -c Release --filter ZzHallSaves --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzHallSaves.cs
public sealed class ZzHallSaves
{
    private readonly ITestOutputHelper _o;

    public ZzHallSaves(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Write()
    {
        if (Environment.GetEnvironmentVariable("ZZ_FROM") is not string from
            || Environment.GetEnvironmentVariable("ZZ_DIR") is not string dir
            || Environment.GetEnvironmentVariable("ZZ_NAME") is not string name)
        {
            return;
        }

        int days = int.Parse(Environment.GetEnvironmentVariable("ZZ_DAYS") ?? "40", System.Globalization.CultureInfo.InvariantCulture);
        SaveOpened opened = SaveFile.Open(from, ShippedConfig.Load());
        Assert.True(opened.Loop is not null, opened.Refusal);
        SimLoop loop = opened.Loop!;
        SimWorld w = loop.World;
        Assert.NotNull(w.TownHall);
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

        var shelves = w.Shelves();
        _o.WriteLine($"ZZS {name} {w.Clock}: {w.Population} alive; records from tick {w.RecordsKeptSinceTick}; {w.FoodSamples.Count} food samples; "
            + string.Join(", ", shelves.Select(s => $"{s.Title} {s.Met}/{s.Entries.Count}"))
            + $"; lost {shelves[2].Entries.Count(e => e.Lost)}; at risk {w.KnowledgeRoster().Count(k => k.AtRisk is not null)}; "
            + $"founders: {string.Join(" | ", w.FoundersRecord().Select(f => $"{f.Name}, {f.Trade}, {f.Ended}"))}");
    }
}

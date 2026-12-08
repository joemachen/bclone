using Kith.Sim.Core;
using Kith.Sim.Persistence;
using System.Text.Json.Nodes;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1101's LABELLED SAVE FOR JOE — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
// Opens ZZ_FROM (a COPY of one of his saves) on today's data — where a band walks in (`nomads_walk_in`) — steps it until a band knocks
// (at most 15 years), and writes it to ZZ_TO with his save's own view section, so he loads it with a band on the road. One ZZN line.
//   cp tools/harness/ZzNomadSave.cs tests/Kith.Sim.Tests/
//   ZZ_FROM=<save> ZZ_TO=<save> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzNomadSave --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzNomadSave.cs
public sealed class ZzNomadSave
{
    private readonly ITestOutputHelper _o;

    public ZzNomadSave(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Write()
    {
        if (Environment.GetEnvironmentVariable("ZZ_FROM") is not string from || Environment.GetEnvironmentVariable("ZZ_TO") is not string to)
        {
            return;
        }

        SaveOpened opened = SaveFile.Open(from, ShippedConfig.Load());
        Assert.True(opened.Loop is not null, opened.Refusal);
        SimLoop loop = opened.Loop!;
        SimWorld w = loop.World;
        string was = w.Clock.SeasonAndYear();
        for (int t = 0; t < w.Config.TicksPerYear * 15 && w.BandComing is null; t++)
        {
            loop.StepOnce();
        }

        Assert.NotNull(w.BandComing);
        JsonObject document = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm"), opened.Header.ShareCode);
        if (opened.View is JsonObject view)
        {
            document["view"] = view.DeepClone();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        SaveFile.Write(to, document);
        _o.WriteLine($"ZZN {Path.GetFileName(from)} {was} -> {w.Clock.SeasonAndYear()}: {w.BandComing!.Band.FamilyNames}, {w.BandComing.Band.People} souls, "
            + $"in at tick {w.BandComing.InAt} ({w.BandComing.InAt - w.Tick} ticks on), from {w.BandComing.Edge} to {w.BandComing.Camp}; written {to}");
        Assert.NotNull(SaveFile.Open(to, ShippedConfig.Load()).Loop?.World.BandComing);
    }
}

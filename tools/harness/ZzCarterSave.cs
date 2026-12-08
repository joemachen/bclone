using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using System.Text.Json.Nodes;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1106's LABELLED SAVE FOR JOE — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
// Opens ZZ_FROM (a COPY of one of his saves) on today's data — where the carter comes (`carter_comes`) — steps it until his cart is
// on the map (at most 25 years), and writes it to ZZ_TO with his save's own view section, so he loads it with the cart on its road.
// One ZZT line: when, why, which road, where he will stand, the tiles to go, and the three wares with their prices.
//   cp tools/harness/ZzCarterSave.cs tests/Kith.Sim.Tests/
//   ZZ_FROM=<save> ZZ_TO=<save> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzCarterSave --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzCarterSave.cs
public sealed class ZzCarterSave
{
    private readonly ITestOutputHelper _o;

    public ZzCarterSave(ITestOutputHelper o) => _o = o;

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
        for (int t = 0; t < w.Config.TicksPerYear * 25 && w.Carter is null; t++)
        {
            loop.StepOnce();
        }

        Assert.NotNull(w.Carter);
        CarterVisit visit = w.Carter!;
        JsonObject document = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm"), opened.Header.ShareCode);
        if (opened.View is JsonObject view)
        {
            document["view"] = view.DeepClone();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        SaveFile.Write(to, document);
        _o.WriteLine($"ZZT {Path.GetFileName(from)} {was} -> {w.Clock.SeasonAndYear()}: called by {visit.Call}, in by side {visit.InSide}, "
            + $"to {w.WhereTheCarterStands}, {visit.Route.Count} tiles; written {to}");
        for (int i = 0; i < visit.Wares.Count; i++)
        {
            (List<(Goods Goods, int Units)> paid, int shortBy) = w.CarterPriceOf(visit.Wares[i]);
            _o.WriteLine($"ZZT   ware {i}: {w.WareName(visit.Wares[i])} - {w.PriceInWords(paid)}{(shortBy > 0 ? $", {shortBy} short" : string.Empty)}");
        }

        Assert.NotNull(SaveFile.Open(to, ShippedConfig.Load()).Loop?.World.Carter);
    }
}

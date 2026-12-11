using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using System.Text.Json.Nodes;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1134's LABELLED SAVE FOR JOE — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
// Founds the valley a COPY of one of his saves names (its share code: seed and every new-game row) on today's build, at tick 0 —
// the founding as the new-game screen makes it — and writes it as ZZ_DIR/ZZ_NAME/ZZ_NAME.save, so he plays the opening
// himself. One ZZS line: what the save holds.
//   cp tools/harness/ZzThornfieldSave.cs tests/Kith.Sim.Tests/
//   ZZ_FROM=<save> ZZ_DIR=<saves folder> ZZ_NAME=thornfield-again dotnet test tests/Kith.Sim.Tests -c Release --filter ZzThornfieldSave --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzThornfieldSave.cs
public sealed class ZzThornfieldSave
{
    private readonly ITestOutputHelper _o;

    public ZzThornfieldSave(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Write()
    {
        if (Environment.GetEnvironmentVariable("ZZ_FROM") is not string from
            || Environment.GetEnvironmentVariable("ZZ_DIR") is not string dir
            || Environment.GetEnvironmentVariable("ZZ_NAME") is not string name)
        {
            return;
        }

        SimConfig shipped = ShippedConfig.Load();
        SaveOpened his = SaveFile.Open(from, shipped);
        Assert.True(his.Header is not null, his.Refusal);
        SimConfig config = SaveGame.ConfigFor(shipped, his.Header!);
        SimLoop loop = SimFactory.CreatePhase0(config, new Kith.Sim.Logging.InMemoryLogSink());
        JsonObject document = SaveGame.Capture(loop, his.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm"), his.Header.ShareCode);
        string to = Path.Combine(dir, name, $"{name}.save");
        Assert.False(File.Exists(to), $"{to} is there already — never written over");
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        SaveFile.Write(to, document);
        SaveOpened back = SaveFile.Open(to, shipped);
        Assert.NotNull(back.Loop);
        _o.WriteLine($"ZZS {name}: {back.Loop!.World.Name}, tick {back.Loop.World.Tick}, {back.Header!.ShareCode}; "
            + $"woodcutter's hut {config.WoodcutterHutStone} stone, a cabin {config.HomeStone}");
    }
}

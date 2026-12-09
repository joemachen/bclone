using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ W11's PRICE MEASUREMENT (`specs/caravan.md §5.5`: "the worths of barley seed and a technique are measured before typed") —
// kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420). Every save under ZZ_SAVES (a
// COPY of his saves) from Year 10 to 40, never stepped: the worth, on the goods' trade_worth scale, of what the carter would take
// in the order he takes it, and the goods that make it up. One ZZP line a save.
//   cp tools/harness/ZzCarterPrice.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzCarterPrice --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzCarterPrice.cs
public sealed class ZzCarterPrice
{
    private static readonly Goods[] Takes =
    {
        Goods.Ale, Goods.WoolCoat, Goods.Clothing, Goods.IronTools, Goods.Tools, Goods.Handcart, Goods.Remedy, Goods.Bread,
        Goods.Leather, Goods.Wool, Goods.Iron, Goods.Flour,
    };

    private readonly ITestOutputHelper _o;

    public ZzCarterPrice(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Read()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        foreach (string dir in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.Ordinal))
        {
            foreach (string file in Directory.GetFiles(dir, "*.save").OrderBy(f => f, StringComparer.Ordinal))
            {
                SaveOpened opened;
                try
                {
                    opened = SaveFile.Open(file, ShippedConfig.Load());
                }
                catch (Exception)
                {
                    continue;
                }

                if (opened.Loop is not SimLoop loop || loop.World.Clock.Year is < 10 or > 40)
                {
                    continue;
                }

                SimWorld w = loop.World;
                long worth = 0;
                var parts = new List<string>();
                foreach (Goods g in Takes)
                {
                    int held = w.InStores(g);
                    if (held > 0)
                    {
                        worth += (long)held * w.GoodsCatalog[g]!.TradeWorth;
                        parts.Add($"{g}={held}");
                    }
                }

                _o.WriteLine($"ZZP {Path.GetFileName(dir)} y{w.Clock.Year} pop={w.Population} hall={(w.TownHall is not null ? 1 : 0)} "
                    + $"worth={worth} {string.Join(' ', parts)}");
            }
        }
    }
}

using Kith.Sim.Config;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Trade step 1 (`trade-economy.md §3`, D1356, D1358): Joe's scale of values, in the data and the C# defaults alike. His
/// words: <i>"firewood = 4, forage = 1, hen = 600, cow = 1000"</i>, and for the hen, asked again, <i>"About 150"</i>. For the sheep, the pig
/// and the goat, asked, <i>"About 330"</i> (D1366). Every
/// other good follows the spec's rule — four times its old worth, raw food staying 1 — and the wandering carter's prices
/// were scaled with it, so what he asks <b>in goods</b> is what it was.
/// </summary>
public sealed class TradeValuesTests
{
    /// <summary>His four anchors, shipped and by default.</summary>
    [Fact]
    public void JoesAnchorsAreInTheDataAndTheDefaultsAlike()
    {
        foreach (SimConfig config in new[] { ShippedConfig.Load(), new SimConfig() })
        {
            Assert.Equal(4, WorthOf(config, Goods.Firewood));
            Assert.Equal(1, WorthOf(config, Goods.Produce));
            Assert.Equal(1000, config.Animals.Single(a => a.Name == "cattle").TradeWorth);
            Assert.Equal(150, config.Animals.Single(a => a.Name == "hen").TradeWorth);

            // ⭐ And a third of a cow each for the sheep, the pig and the goat — Joe, asked, *"About 330"* (D1366).
            foreach (string kind in new[] { "sheep", "pig", "goat" })
            {
                Assert.True(config.Animals.Single(a => a.Name == kind).TradeWorth == 330, $"a {kind} is not worth Joe's 330");
            }
        }
    }

    /// <summary>
    /// The spec's rule for the rest: a good that is eaten as it comes (nutrition 1) or milk stays 1; every other good is
    /// four times what it was. The old worths are written here, so the rule is checked against them and not against itself.
    /// </summary>
    [Fact]
    public void EveryOtherGoodIsFourTimesItsOldWorth()
    {
        var old = new Dictionary<string, int>
        {
            ["stone"] = 2, ["stone tools"] = 8, ["iron"] = 3, ["leather"] = 3, ["iron tools"] = 20, ["flour"] = 2,
            ["bread"] = 2, ["clothing"] = 8, ["handcarts"] = 20, ["ale"] = 2, ["remedy"] = 3, ["wool"] = 2,
            ["wool coats"] = 8, ["cider"] = 2, ["perry"] = 2, ["mead"] = 2, ["cheese"] = 2, ["smoked meat"] = 2,
            ["smoked fish"] = 2, ["planks"] = 2, ["cut stone"] = 3, ["bricks"] = 2, ["roof tiles"] = 2, ["slate"] = 3,
        };

        foreach (GoodRow row in ShippedConfig.Load().GoodsCatalog)
        {
            bool raw = row.Nutrition == 1 || row.Id == (int)Goods.Milk;
            int expected = raw ? 1 : 4 * old.GetValueOrDefault(row.Name, 1);
            Assert.True(row.TradeWorth == expected, $"{row.Name} is worth {row.TradeWorth}; the rule gives {expected}.");
        }
    }

    /// <summary>
    /// ⭐ The carter's prices in goods did not move: each ware's worth over each good he takes, rounded up as he rounds it, is
    /// what it was before the scale (the old worths are written here). His wares were scaled four times with the goods.
    /// </summary>
    [Fact]
    public void TheCartersPricesInGoodsAreWhatTheyWere()
    {
        var oldWare = new Dictionary<string, int> { ["cattle"] = 600, ["sheep"] = 200, ["barley"] = 100, ["technique"] = 250 };
        var oldGood = new Dictionary<Goods, int>
        {
            [Goods.Ale] = 2, [Goods.WoolCoat] = 8, [Goods.Clothing] = 8, [Goods.IronTools] = 20, [Goods.Tools] = 8,
            [Goods.Handcart] = 20, [Goods.Remedy] = 3, [Goods.Bread] = 2, [Goods.Leather] = 3, [Goods.Wool] = 2,
            [Goods.Iron] = 3, [Goods.Flour] = 2,
        };

        foreach (SimConfig config in new[] { ShippedConfig.Load(), new SimConfig() })
        {
            Assert.Equal(oldWare.Count, config.CarterWares.Count);
            foreach (CarterWareRow ware in config.CarterWares)
            {
                foreach (Goods goods in config.CarterTakes)
                {
                    int now = Units(ware.Worth, WorthOf(config, goods));
                    int then = Units(oldWare[ware.Id], oldGood[goods]);
                    Assert.True(now == then, $"{ware.Id} costs {now} {goods} now and cost {then}.");
                }
            }
        }

        static int Units(int worth, int each) => (worth + each - 1) / each;
    }

    private static int WorthOf(SimConfig config, Goods goods) => config.GoodsCatalog.Single(g => g.Id == (int)goods).TradeWorth;
}

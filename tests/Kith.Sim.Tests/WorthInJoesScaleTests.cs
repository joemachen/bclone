using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The Trade tab's worth in Joe's scale (`trade-economy.md §6.4`, D1369). The sim keeps a unit's worth in hundredths of its
/// <c>trade_worth</c> (D1076), so the tab read firewood 400 and a cow 100,000 where Joe wrote <i>"firewood = 4 … cow = 1000"</i>.
/// What is said is divided back, exactly: a whole number as he wrote it, a part only where a town's want leaves one.
/// </summary>
public sealed class WorthInJoesScaleTests
{
    /// <summary>Hundredths said in his scale: whole as written, a part to two places at most, never rounded.</summary>
    [Theory]
    [InlineData(400L, "4")]
    [InlineData(100L, "1")]
    [InlineData(100_000L, "1,000")]
    [InlineData(15_000L, "150")]
    [InlineData(33_000L, "330")]
    [InlineData(250L, "2.5")]
    [InlineData(252L, "2.52")]
    [InlineData(90L, "0.9")]
    [InlineData(123_456L, "1,234.56")]
    [InlineData(0L, "0")]
    public void AWorthIsSaidInJoesScale(long hundredths, string said) => Assert.Equal(said, SimWorld.SayWorth(hundredths));

    /// <summary>
    /// His anchors, as a town at its fill asks or offers them on the Trade tab: firewood 4, a cow 1,000, a hen 150, a sheep, a
    /// pig and a goat 330 — and the offer's words say the same number.
    /// </summary>
    [Fact]
    public void HisAnchorsReadAsHeWroteThem()
    {
        SimWorld world = AwakeRegion();
        int wanting = Enumerable.Range(0, world.Config.Neighbours.Count)
            .First(n => world.Config.Neighbours[n].Wants.Any(w => w.Goods == Goods.Firewood));
        int size = world.Config.Neighbours[wanting].Wants.First(w => w.Goods == Goods.Firewood).Amount;
        world.NeighbourStocks[wanting].Held[(int)Goods.Firewood] = size;

        Assert.Equal("4", SimWorld.SayWorth(world.OfferOf(wanting, Goods.Firewood)!.Value));
        Assert.StartsWith($"{world.NeighbourName(wanting)} has its fill of firewood: 4 each.\nworth 4 × wants it 100% = 4",
            world.SayTheOffer(wanting, Goods.Firewood), StringComparison.Ordinal);

        var his = new Dictionary<string, string> { ["cattle"] = "1,000", ["hen"] = "150", ["sheep"] = "330", ["pig"] = "330", ["goat"] = "330" };
        int seen = 0;
        for (int kind = 0; kind < world.Config.Animals.Count; kind++)
        {
            string name = world.Config.Animals[kind].Name;
            int? town = Enumerable.Range(0, world.Config.Neighbours.Count)
                .Select(n => (int?)n).FirstOrDefault(n => world.Config.Neighbours[n!.Value].HeadMadeOf(kind) > 0);
            if (town is not int n || !his.TryGetValue(name, out string? want))
            {
                continue;
            }

            world.NeighbourStocks[n].SetHeadOf(kind, world.Config.Neighbours[n].HeadMadeOf(kind));
            Assert.True(SimWorld.SayWorth(world.AskOfAnimals(n, kind)!.Value) == want,
                $"a {name} at its town's fill reads {SimWorld.SayWorth(world.AskOfAnimals(n, kind)!.Value)}, not Joe's {want}");
            seen++;
        }

        Assert.True(seen >= 2, $"the premise: towns sell at least the cattle and one other kind ({seen} seen)");
    }

    /// <summary>⭐ A price is the nearest whole of Joe's scale, a half up, never below 1 (D1371, <i>"Prices whole in the game"</i>).</summary>
    [Theory]
    [InlineData(400, 400)]
    [InlineData(252, 300)]
    [InlineData(250, 300)]
    [InlineData(249, 200)]
    [InlineData(25, 100)]
    [InlineData(0, 100)]
    [InlineData(100_000, 100_000)]
    [InlineData(16_500, 16_500)]
    public void APriceIsTheNearestWholeAndNeverBelowOne(int hundredths, int whole) => Assert.Equal(whole, SimWorld.Whole(hundredths));

    /// <summary>
    /// ⭐ Every price every town asks or offers, goods and beasts, at every fill from none to twice its size, is a whole number
    /// of Joe's scale and at least 1 — so the Trade tab never shows a part.
    /// </summary>
    [Fact]
    public void EveryPriceEveryTownGivesIsWhole()
    {
        SimWorld world = AwakeRegion();
        int priced = 0;
        for (int n = 0; n < world.Config.Neighbours.Count; n++)
        {
            NeighbourRow row = world.Config.Neighbours[n];
            foreach ((MaterialCost line, bool made) in row.Makes.Select(m => (m, true)).Concat(row.Wants.Select(w => (w, false))))
            {
                for (int fill = 0; fill <= 8; fill++)
                {
                    world.NeighbourStocks[n].Held[(int)line.Goods] = line.Amount * fill / 4;
                    int price = made ? world.AskOf(n, line.Goods)!.Value : world.OfferOf(n, line.Goods)!.Value;
                    Assert.True(price >= 100 && price % 100 == 0, $"{world.GoodsCatalog.NameOf(line.Goods)} at fill {fill}/4 is priced {price} hundredths");
                    Assert.DoesNotContain(".", SimWorld.SayWorth(price), StringComparison.Ordinal);
                    priced++;
                }
            }

            for (int kind = 0; kind < world.Config.Animals.Count; kind++)
            {
                if (row.HeadMadeOf(kind) is int size and > 0)
                {
                    for (int fill = 0; fill <= 8; fill++)
                    {
                        world.NeighbourStocks[n].SetHeadOf(kind, size * fill / 4);
                        int price = world.AskOfAnimals(n, kind)!.Value;
                        Assert.True(price >= 100 && price % 100 == 0, $"a {world.Config.Animals[kind].Name} at fill {fill}/4 is priced {price} hundredths");
                        priced++;
                    }
                }
            }
        }

        Assert.True(priced > 50, $"the premise: the towns price goods and beasts ({priced} prices read)");
    }

    /// <summary>A price taken to the nearest whole says so under its sum; an exact one does not.</summary>
    [Fact]
    public void ARoundedOfferSaysSo()
    {
        SimWorld world = AwakeRegion();
        int wanting = Enumerable.Range(0, world.Config.Neighbours.Count)
            .First(n => world.Config.Neighbours[n].Wants.Any(w => w.Goods == Goods.Firewood));
        int size = world.Config.Neighbours[wanting].Wants.First(w => w.Goods == Goods.Firewood).Amount;
        world.NeighbourStocks[wanting].Held[(int)Goods.Firewood] = size * 137 / 100; // wants it 63%: 4 × 63% = 2.52
        Assert.EndsWith("× wants it 63% = 3, to the nearest whole", world.SayTheOffer(wanting, Goods.Firewood), StringComparison.Ordinal);
        world.NeighbourStocks[wanting].Held[(int)Goods.Firewood] = size;
        Assert.EndsWith("× wants it 100% = 4", world.SayTheOffer(wanting, Goods.Firewood), StringComparison.Ordinal);
    }

    private static SimWorld AwakeRegion()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        return loop.World;
    }
}

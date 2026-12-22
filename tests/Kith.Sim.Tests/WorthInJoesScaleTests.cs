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

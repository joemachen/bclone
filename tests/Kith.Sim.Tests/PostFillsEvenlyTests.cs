using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The post fills evenly (Joe, D1078: <i>"Yes, all three"</i>): what the merchant carries down is, of the goods the post is
/// short of with room for them, the one it is furthest below its number of — the one it held least of until the number became
/// the post's own (D1361), which with equal numbers is the same good. Until D1078 it was the first in id order, and the art
/// lane's mock found a post 797 of 800 meat with eight goods sold. ⚠️ Stone and iron since D1361, not firewood and meat: those
/// two carry a winter guard, which is not what these tests are about.
/// </summary>
public sealed class PostFillsEvenlyTests
{
    private static (SimWorld World, StoreBuilding Post) APost()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        Workplace post = TradeTests.RaiseAPost(loop.World);
        return (loop.World, loop.World.PostStoreOf(post)!);
    }

    /// <summary><paramref name="units"/> of <paramref name="goods"/> into the village's stores, and the post's number set high above what the post can hold.</summary>
    private static void Surplus(SimWorld world, Goods goods, int units)
    {
        int put = 0;
        foreach (StoreBuilding store in world.StoreBuildings.Where(s => s.Kind != StoreKind.TradingPost))
        {
            if (put < units && store.Catalog.StoredBy(goods, store.Kind))
            {
                put += store.Put(goods, units - put);
            }
        }

        Assert.Equal(units, put);
        Assert.True(world.SetTradeKeep(goods, 10_000).Allowed);
        Assert.Equal(world.InStores(goods), world.SpareForThePost(goods));
    }

    /// <summary>One merchant's run, as the errand makes it: the good chosen, taken from a store holding it, put at the post.</summary>
    private static bool OneRun(SimWorld world, StoreBuilding post, int armful)
    {
        if (world.GoodToSell(post) is not Goods goods)
        {
            return false;
        }

        int units = Math.Min(Math.Min(armful, world.ToCarryDown(goods, post)), post.RoomFor(goods));
        StoreBuilding source = world.StoreBuildings.First(s => s.Kind != StoreKind.TradingPost && s.Store[goods] >= units);
        Assert.True(source.Store.TryTake(goods, units));
        Assert.Equal(units, post.Put(goods, units));
        return true;
    }

    /// <summary>Of two goods at the post, the one it holds least of goes down — whatever their order; among equals, the first.</summary>
    [Fact]
    public void TheGoodThePostHoldsLeastOfGoesDown()
    {
        (SimWorld world, StoreBuilding post) = APost();
        Surplus(world, Goods.Stone, 500);
        Surplus(world, Goods.Iron, 500);

        Assert.Equal(Goods.Stone, world.GoodToSell(post));   // none of either there: the first
        post.Put(Goods.Stone, 40);
        Assert.Equal(Goods.Iron, world.GoodToSell(post));
        post.Put(Goods.Iron, 41);
        Assert.Equal(Goods.Stone, world.GoodToSell(post));
    }

    /// <summary>
    /// ⭐ The mock's post, in small: a big surplus of an early good (stone, 1,000, more than the post holds) beside a later one (iron, 500). Run by run
    /// until the post is full, it holds about as much of each — never all of the first, as it did before D1078.
    /// </summary>
    [Fact]
    public void ABigSurplusOfAnEarlyGoodNoLongerFillsThePost()
    {
        (SimWorld world, StoreBuilding post) = APost();
        int room = post.Store.FreeSpace;
        Assert.True(room is > 100 and < 1000, $"the post's room is {room}");
        Surplus(world, Goods.Stone, 1000);
        Surplus(world, Goods.Iron, 500);

        int runs = 0;
        while (OneRun(world, post, armful: 30))
        {
            runs++;
            Assert.True(Math.Abs(post.Store[Goods.Stone] - post.Store[Goods.Iron]) <= 30, $"run {runs}: {post.Store[Goods.Stone]} stone, {post.Store[Goods.Iron]} iron");
        }

        Assert.Equal(0, post.Store.FreeSpace);
        Assert.InRange(post.Store[Goods.Iron], (room / 2) - 30, (room / 2) + 30);
    }
}

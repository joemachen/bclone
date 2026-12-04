using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W10 step 5 (`specs/warm-clothing.md §5.6`, call 8; call 10): <b>wool and the wool coat are nowhere until the first sheep</b>
/// — no list, no limit, no word of the region's — and today's clothing is <i>"leather coats"</i> on screen beside them, while
/// every save and key still says <i>"clothing"</i>.
/// </summary>
public sealed class WoolKnownTests
{
    private const int Sheep = 1;

    private static SimWorld APostAwake()
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink());
        TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        return loop.World;
    }

    [Fact]
    public void ClothingIsShownAsLeatherCoatsAndKeepsItsName()
    {
        GoodsCatalog goods = SimFactory.CreatePhase0(ShippedConfig.Established(), new InMemoryLogSink()).World.GoodsCatalog;
        Assert.Equal("clothing", goods.NameOf(Goods.Clothing));
        Assert.Equal("leather coats", goods.ShownNameOf(Goods.Clothing));
        Assert.Equal("wool coats", goods.ShownNameOf(Goods.WoolCoat));
        Assert.Equal("wool", goods.ShownNameOf(Goods.Wool));
    }

    /// <summary>Each way the village comes to know of wool, alone — and a cattle herd, or an empty sheep barn, is none of them.</summary>
    [Fact]
    public void WoolWaitsOnTheFirstSheep()
    {
        SimWorld world = APostAwake();
        StoreBuilding warehouse = world.AnyStoreOf(StoreKind.Warehouse);
        void Unknown(string why)
        {
            Assert.False(world.WoolIsKnown(), why);
            Assert.False(world.KnowsOf(Goods.Wool), why);
            Assert.False(world.KnowsOf(Goods.WoolCoat), why);
        }

        void Known(string why)
        {
            Assert.True(world.WoolIsKnown(), why);
            Assert.True(world.KnowsOf(Goods.Wool), why);
            Assert.True(world.KnowsOf(Goods.WoolCoat), why);
        }

        Unknown("at the start");
        world.WoolEverHeld = 1;
        Known("a fleece once held");
        world.WoolEverHeld = 0;

        warehouse.Store.Add(Goods.WoolCoat, 1);
        Known("a wool coat in a store");
        warehouse.Store.TakeAll(Goods.WoolCoat);

        warehouse.Store.Add(Goods.Wool, 1);
        Known("wool in a store");
        warehouse.Store.TakeAll(Goods.Wool);

        Workplace cattle = HerdTests.RaiseABarn(world);
        cattle.HerdHead = 4;
        Unknown("a herd of cattle");

        Workplace flock = HerdTests.RaiseABarn(world);
        Assert.True(world.SetHerdKind(flock, Sheep).Allowed);
        Unknown("a sheep barn with no sheep yet");
        flock.HerdHead = 3;
        Known("the first sheep landed");
    }

    [Fact]
    public void TheRegionNamesNoWoolUntilTheFirstSheep()
    {
        SimWorld world = APostAwake();
        string Region() => string.Join(" | ", world.SayTheRegion().Select(r => r.Words));
        string Brief() => string.Join(" | ", world.SayTheRegionInBrief());

        Assert.DoesNotContain("wool", Region(), StringComparison.Ordinal);
        Assert.DoesNotContain("wool", Brief(), StringComparison.Ordinal);
        world.WoolEverHeld = 1;
        Assert.Contains("wool coats", Region(), StringComparison.Ordinal); // the full words list every make, plenty or low
    }
}

using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Trade step 3 (`trade-economy.md §5`, D1362): beasts aboard are rows of the boat's side of the Trade tab, picked like any
/// good — Joe's <i>"i can click the amounts of goods they have that i want (e.g., 3 cows) and then offer 750 firewood in
/// exchange. if it adds up, the trade can be completed ... my new cows go to the holding pen or barn"</i>. Refused, in the
/// holding pen's words, when no barn of the kind and no pen has room for every head.
/// </summary>
public sealed class BeastsOnTheTradeTabTests
{
    private const int Cattle = 0;

    /// <summary>A post with the region awake, firewood for sale there, and a boat from the hills tied up with five cattle aboard.</summary>
    private static (SimWorld World, StoreBuilding Post, InMemoryLogSink Log) TiedUp(int firewood = 600)
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
        Workplace postWorkplace = TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        SimWorld world = loop.World;
        StoreBuilding post = world.PostStoreOf(postWorkplace)!;
        world.TradeKeep.Set(Goods.Firewood, 0);
        Assert.Equal(firewood, post.Put(Goods.Firewood, firewood));
        var head = new int[world.Config.Animals.Count];
        head[Cattle] = 5;
        world.Boat = new TradeBoat
        {
            NeighbourId = 0,
            AppearsAtTick = world.Tick - 1,
            DocksAtTick = world.Tick - 1,
            LeavesAtTick = world.Tick + world.BoatDockTicks,
            GoodsLeftAboard = new int[post.Store.Slots],
            HeadLeftAboard = head,
        };
        Assert.True(world.BoatIsDocked);
        Assert.True(world.AskOfAnimals(0, Cattle) is > 0, "the premise: the hills sell cattle");
        return (world, post, log);
    }

    private static int FirewoodFor(SimWorld world, int cattle)
    {
        long ask = world.AskOfAnimals(0, Cattle)!.Value, offer = world.OfferOf(0, Goods.Firewood)!.Value;
        return (int)(((cattle * ask) + offer - 1) / offer);
    }

    private static readonly Dictionary<Goods, int> Nothing = new();

    /// <summary>The beasts aboard are listed on the boat's side, head and worth a head.</summary>
    [Fact]
    public void TheBeastsAboardAreRowsOfTheBoatsSide()
    {
        (SimWorld world, _, _) = TiedUp();
        Assert.Equal(new HandTradeBeast(Cattle, 5, world.AskOfAnimals(0, Cattle)!.Value), Assert.Single(world.BeastsTheBoatTrades()));

        world.Boat = world.Boat! with { DocksAtTick = world.Tick + 5, LeavesAtTick = world.Tick + 50 };
        Assert.Empty(world.BeastsTheBoatTrades()); // not tied up yet: nothing to pick
    }

    /// <summary>Three cattle against the firewood that pays for them: the trade goes through, and the three walk to the pen.</summary>
    [Fact]
    public void ThreeCattleForFirewoodTradeWhenItAddsUpAndAPenHasRoom()
    {
        (SimWorld world, StoreBuilding post, _) = TiedUp();
        Pen pen = HoldingPenTests.RaiseAPen(world);
        Assert.True(pen.Holds >= 3, $"the premise: a pen holds three ({pen.Holds})");
        int kept = world.HeadKept(Cattle), hills = world.NeighbourStocks[0].HeadOf(Cattle), firewood = post.Store[Goods.Firewood];
        int pay = FirewoodFor(world, 3);

        PlacementVerdict said = world.TradeByHand(new Dictionary<Goods, int> { [Goods.Firewood] = pay }, Nothing, new Dictionary<int, int> { [Cattle] = 3 });

        Assert.True(said.Allowed, said.Reason);
        Assert.Contains("3 cattle", said.Warning, StringComparison.Ordinal);
        Assert.Equal(2, world.Boat!.HeadLeftAboard![Cattle]);
        Assert.Equal(hills - 3, world.NeighbourStocks[0].HeadOf(Cattle));
        Assert.Equal(kept + 3, world.HeadKept(Cattle)); // walking to the pen, counted as the village's
        Assert.Equal(firewood - pay, post.Store[Goods.Firewood]);
    }

    /// <summary>⛔ Short of worth by one firewood: refused, and nothing moved.</summary>
    [Fact]
    public void ThreeCattleForTooLittleFirewoodAreRefused()
    {
        (SimWorld world, _, _) = TiedUp();
        _ = HoldingPenTests.RaiseAPen(world);
        ulong before = StateHash.Compute(world);

        PlacementVerdict said = world.TradeByHand(new Dictionary<Goods, int> { [Goods.Firewood] = FirewoodFor(world, 3) - 1 }, Nothing, new Dictionary<int, int> { [Cattle] = 3 });

        Assert.False(said.Allowed);
        Assert.Contains("worth", said.Reason, StringComparison.Ordinal);
        Assert.Equal(before, StateHash.Compute(world));
    }

    /// <summary>⛔ No barn and no pen: refused in the holding pen's words, and nothing moved.</summary>
    [Fact]
    public void WithNowhereToHoldThemTheTradeIsRefusedAndSaysWhy()
    {
        (SimWorld world, _, _) = TiedUp();
        Assert.Empty(world.Pens);
        ulong before = StateHash.Compute(world);

        PlacementVerdict said = world.TradeByHand(new Dictionary<Goods, int> { [Goods.Firewood] = FirewoodFor(world, 3) }, Nothing, new Dictionary<int, int> { [Cattle] = 3 });

        Assert.False(said.Allowed);
        Assert.Equal("No barn or pen has room for 3 cattle — build a pen to hold them.", said.Reason);
        Assert.Equal(before, StateHash.Compute(world));
        Assert.Equal(5, world.Boat!.HeadLeftAboard![Cattle]);
    }

    /// <summary>⛔ More head than are aboard: refused.</summary>
    [Fact]
    public void MoreCattleThanAreAboardAreRefused()
    {
        (SimWorld world, _, _) = TiedUp();
        _ = HoldingPenTests.RaiseAPen(world);

        PlacementVerdict said = world.TradeByHand(new Dictionary<Goods, int> { [Goods.Firewood] = 1 }, Nothing, new Dictionary<int, int> { [Cattle] = 6 });

        Assert.False(said.Allowed);
        Assert.Contains("has 5 cattle aboard, not 6", said.Reason, StringComparison.Ordinal);
    }
}

using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Trading by hand with a tied-up boat (Joe, D1057: <c>specs/trade-window.md</c> Q1 A; built D1076, §5): the two sides'
/// rows, and <c>TradeByHand</c> — refused unless the give covers the take at the day's rates and everything fits, and then
/// every unit conserved.
/// </summary>
public sealed class HandTradeTests
{
    private const int Hold = 1_000_000;

    /// <summary>
    /// A post with the region awake, <paramref name="firewood"/> for sale there (kept at none), and a boat from neighbour 0 tied
    /// up with <paramref name="aboard"/> of the cheapest good it makes left aboard.
    /// </summary>
    private static (SimWorld World, StoreBuilding Post, InMemoryLogSink Log, Goods Made) TiedUp(int firewood = 400, int aboard = 50, int hold = Hold)
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established() with { TradeBoatHold = hold }, log);
        Workplace postWorkplace = TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        SimWorld world = loop.World;
        StoreBuilding post = world.PostStoreOf(postWorkplace)!;
        world.TradeKeep.Set(Goods.Firewood, 0);
        post.Put(Goods.Firewood, firewood);
        Assert.Equal(firewood, post.Store[Goods.Firewood]);
        Assert.True(world.OfferOf(0, Goods.Firewood) is > 0, "neighbour 0 wants firewood");

        Goods made = Enumerable.Range(0, post.Store.Slots).Select(g => (Goods)g)
            .Where(g => g != Goods.Firewood && world.AskOf(0, g) is > 0)
            .OrderBy(g => world.AskOf(0, g)).ThenBy(g => (int)g).First();
        var left = new int[post.Store.Slots];
        left[(int)made] = aboard;
        world.Boat = new TradeBoat
        {
            NeighbourId = 0,
            AppearsAtTick = world.Tick - 1,
            DocksAtTick = world.Tick - 1,
            LeavesAtTick = world.Tick + world.BoatDockTicks,
            GoodsLeftAboard = left,
            HeadLeftAboard = new int[world.Config.Animals.Count],
        };
        Assert.True(world.BoatIsDocked);
        return (world, post, log, made);
    }

    private static Dictionary<Goods, int> Of(Goods goods, int units) => new() { [goods] = units };

    private static readonly Dictionary<Goods, int> Nothing = new();

    /// <summary>The firewood that pays for <paramref name="units"/> of <paramref name="made"/> at today's rates, rounded up.</summary>
    private static int FirewoodFor(SimWorld world, Goods made, int units)
    {
        int ask = world.AskOf(0, made)!.Value;
        int offer = world.OfferOf(0, Goods.Firewood)!.Value;
        return ((units * ask) + offer - 1) / offer;
    }

    /// <summary>⛔ Refused with <paramref name="phrase"/> in its reason, and nothing in the village moved.</summary>
    private static void Refused(SimWorld world, IReadOnlyDictionary<Goods, int> give, IReadOnlyDictionary<Goods, int> take, string phrase)
    {
        ulong before = StateHash.Compute(world);
        int[] aboard = (int[])world.Boat!.GoodsLeftAboard!.Clone();
        PlacementVerdict said = world.TradeByHand(give, take);
        Assert.False(said.Allowed);
        Assert.Contains(phrase, said.Reason, StringComparison.Ordinal);
        Assert.Equal(before, StateHash.Compute(world));
        Assert.Equal(aboard, world.Boat!.GoodsLeftAboard);
    }

    /// <summary>The Trade tab's two sides: what is left aboard at its ask, what is for sale at the post at its offer.</summary>
    [Fact]
    public void TheTradeTabListsWhatIsAboardAndWhatIsForSale()
    {
        (SimWorld world, StoreBuilding post, _, Goods made) = TiedUp(firewood: 400, aboard: 50);

        var (aboard, forSale) = world.WhatTheBoatTrades()!.Value;

        Assert.Equal(new HandTradeRow(made, 50, world.AskOf(0, made)!.Value), Assert.Single(aboard));
        Assert.Contains(new HandTradeRow(Goods.Firewood, 400, world.OfferOf(0, Goods.Firewood)!.Value, world.SayTheOffer(0, Goods.Firewood)!), forSale); // with why, D1363
        Assert.All(forSale, row => Assert.NotNull(world.TradeKeep.For(row.Goods)));

        // ⛔ A good at the post the neighbour wants but the village does not sell (no Keep set) is not for sale.
        Goods unsold = Enumerable.Range(0, post.Store.Slots).Select(g => (Goods)g)
            .First(g => world.TradeKeep.For(g) is null && world.OfferOf(0, g) is > 0 && post.RoomFor(g) >= 10);
        Assert.Equal(10, post.Put(unsold, 10));
        Assert.DoesNotContain(world.WhatTheBoatTrades()!.Value.ForSale, row => row.Goods == unsold);
        Assert.All(forSale, row => Assert.Equal(post.Store[row.Goods], row.Units));
    }

    /// <summary>No boat tied up, no rows — before it docks and after it leaves.</summary>
    [Fact]
    public void WithNoBoatTiedUpThereIsNothingToList()
    {
        (SimWorld world, _, _, _) = TiedUp();
        world.Boat = world.Boat! with { DocksAtTick = world.Tick + 5, LeavesAtTick = world.Tick + 50 };
        Assert.Null(world.WhatTheBoatTrades());
        world.Boat = world.Boat! with { DocksAtTick = world.Tick - 50, LeavesAtTick = world.Tick - 1 };
        Assert.Null(world.WhatTheBoatTrades());
    }

    /// <summary>
    /// ⭐ A give that covers the take moves every unit at once and conserves it: the post's firewood to the neighbour, the
    /// boat's goods to the post, one log line, and the boat's cargo down by what landed.
    /// </summary>
    [Fact]
    public void ATradeThatCoversItsTakeMovesEveryUnitAndConservesIt()
    {
        (SimWorld world, StoreBuilding post, InMemoryLogSink log, Goods made) = TiedUp(firewood: 400, aboard: 50);
        NeighbourStock stock = world.NeighbourStocks[0];
        int firewoodThere = post.Store[Goods.Firewood];
        int madeThere = post.Store[made];
        int heldFirewood = stock.Held[(int)Goods.Firewood];
        int heldMade = stock.Held[(int)made];
        int give = FirewoodFor(world, made, 20);
        Assert.True(give <= firewoodThere, $"20 {made} costs {give} firewood");

        PlacementVerdict said = world.TradeByHand(Of(Goods.Firewood, give), Of(made, 20));

        Assert.True(said.Allowed, said.Reason);
        Assert.Contains("traded by hand with the boat from", said.Warning, StringComparison.Ordinal);
        Assert.Equal(firewoodThere - give, post.Store[Goods.Firewood]);
        Assert.Equal(madeThere + 20, post.Store[made]);
        Assert.Equal(30, world.Boat!.GoodsLeftAboard![(int)made]);
        Assert.Equal(heldFirewood + give, stock.Held[(int)Goods.Firewood]);
        Assert.Equal(heldMade - 20, stock.Held[(int)made]);
        Assert.Contains(log.Entries, e => e.Message.Contains("traded by hand with the boat from", StringComparison.Ordinal));
    }

    /// <summary>⛔ A give worth less than the take, by one unit of firewood, is refused, and nothing moves.</summary>
    [Fact]
    public void AGiveWorthLessThanTheTakeIsRefused()
    {
        (SimWorld world, _, _, Goods made) = TiedUp(firewood: 400, aboard: 50);
        int give = FirewoodFor(world, made, 20);
        int ask = world.AskOf(0, made)!.Value;
        int offer = world.OfferOf(0, Goods.Firewood)!.Value;
        Assert.True((give - 1) * offer < 20 * ask, "one firewood fewer must fall short");

        Refused(world, Of(Goods.Firewood, give - 1), Of(made, 20), "What you give is worth");
    }

    /// <summary>Worth given beyond the take is the boat's, and the verdict says how much.</summary>
    [Fact]
    public void OverpayingIsAllowedAndSaysSo()
    {
        (SimWorld world, _, _, Goods made) = TiedUp(firewood: 400, aboard: 50);
        int give = FirewoodFor(world, made, 5) + 10;

        PlacementVerdict said = world.TradeByHand(Of(Goods.Firewood, give), Of(made, 5));

        Assert.True(said.Allowed, said.Reason);
        Assert.Contains("worth more than it gave", said.Warning, StringComparison.Ordinal);
    }

    /// <summary>⛔ Each refusal of §5.2 says why, and nothing moves.</summary>
    [Fact]
    public void EachRefusalSaysWhyAndMovesNothing()
    {
        (SimWorld world, StoreBuilding post, _, Goods made) = TiedUp(firewood: 400, aboard: 50);
        int give = FirewoodFor(world, made, 10);

        Refused(world, Of(Goods.Firewood, give), Nothing, "Pick something to take");
        Refused(world, Of(Goods.Firewood, -1), Of(made, 10), "less than none");
        Refused(world, Of(Goods.Firewood, 400), Of(made, 51), "aboard, not 51");
        Refused(world, Of(Goods.Firewood, 401), Of(made, 10), "The post has 400");

        Goods unsold = Enumerable.Range(0, post.Store.Slots).Select(g => (Goods)g)
            .First(g => world.TradeKeep.For(g) is null && world.OfferOf(0, g) is > 0 && post.RoomFor(g) >= 10);
        Assert.Equal(10, post.Put(unsold, 10));
        Refused(world, Of(unsold, 10), Of(made, 1), "does not sell");

        Goods unwanted = Enumerable.Range(0, post.Store.Slots).Select(g => (Goods)g)
            .First(g => world.OfferOf(0, g) is null && post.RoomFor(g) >= 10);
        world.TradeKeep.Set(unwanted, 0);
        Assert.Equal(10, post.Put(unwanted, 10));
        Refused(world, Of(unwanted, 10), Of(made, 1), "does not want");

        Goods notMade = Enumerable.Range(0, post.Store.Slots).Select(g => (Goods)g).First(g => world.AskOf(0, g) is null);
        world.Boat!.GoodsLeftAboard![(int)notMade] = 5;
        Refused(world, Of(Goods.Firewood, 400), Of(notMade, 1), "asks nothing for");
        world.Boat!.GoodsLeftAboard![(int)notMade] = 0;

        world.Boat = world.Boat! with { DocksAtTick = world.Tick + 5, LeavesAtTick = world.Tick + 50 };
        Refused(world, Of(Goods.Firewood, give), Of(made, 10), "No boat is tied up");
    }

    /// <summary>⛔ More given than the boat's hold takes in one trade is refused.</summary>
    [Fact]
    public void AGiveBeyondTheHoldIsRefused()
    {
        (SimWorld world, _, _, Goods made) = TiedUp(firewood: 400, aboard: 50, hold: 30);
        int give = FirewoodFor(world, made, 5);
        Assert.True(give <= 30);

        Refused(world, Of(Goods.Firewood, 31), Of(made, 5), "no more than 30");
        Assert.True(world.TradeByHand(Of(Goods.Firewood, give), Of(made, 5)).Allowed);
    }

    /// <summary>
    /// ⛔ A take that would not fit at the post, even once the give has gone, is refused — a full post, firewood made scarce
    /// (so dear) and the good taken made plentiful (so cheap), so the worth covers it and only the room refuses.
    /// </summary>
    [Fact]
    public void ATakeThatWouldNotFitAtThePostIsRefused()
    {
        (SimWorld world, StoreBuilding post, _, Goods made) = TiedUp(firewood: 100, aboard: 400);
        world.NeighbourStocks[0].Held[(int)Goods.Firewood] = 0;
        world.NeighbourStocks[0].Held[(int)made] = 1_000_000;
        post.Store.Capacity = post.Store.Held;
        int ask = world.AskOf(0, made)!.Value;
        int offer = world.OfferOf(0, Goods.Firewood)!.Value;
        int take = 100 * offer / ask;
        Assert.True(take > 100, $"100 firewood at {offer} buys {take} at {ask}: no more than the room it frees");

        Refused(world, Of(Goods.Firewood, 100), Of(made, take), "no room");
        Assert.True(world.TradeByHand(Of(Goods.Firewood, 100), Of(made, 100)).Allowed);
        Assert.Equal(0, post.Store.FreeSpace);
    }

    /// <summary>
    /// ⭐ <c>WouldHoldAll</c> is <c>Put</c>'s own rule asked ahead: for gives and takes on both sides of a shared roof, it says
    /// yes exactly when taking the give out and putting the take in, good by good in id order, lands every unit — on the
    /// founding cart, which shares its roof with food (so the half rule binds, D409), and on the post, which keeps no halves.
    /// </summary>
    [Theory]
    [InlineData(StoreKind.Cart)]
    [InlineData(StoreKind.TradingPost)]
    public void WouldHoldAllAgreesWithPutGoodByGood(StoreKind kind)
    {
        // The cart is a cold start's own building (D64); the post holds anything and keeps no halves.
        SimWorld world = kind == StoreKind.Cart
            ? SimFactory.CreatePhase0(ShippedConfig.Established() with { FoundingBuildings = false }, new InMemoryLogSink()).World
            : TiedUp(firewood: 0).World;
        StoreBuilding store = world.StoreBuildings.First(s => s.Kind == kind);
        bool Holds(Goods g, bool food) =>
            (kind == StoreKind.TradingPost || store.Catalog.StoredBy(g, kind)) && store.Catalog.FoodSideOfTheRoof((int)g) == food;
        Goods[] all = Enumerable.Range(0, store.Store.Slots).Select(g => (Goods)g).ToArray();
        Goods? foodOrNone = all.Where(g => Holds(g, true)).Select(g => (Goods?)g).FirstOrDefault();
        Goods other = all.First(g => Holds(g, false));
        Assert.True(kind != StoreKind.Cart || foodOrNone is not null, "the cart holds food");
        Goods food = foodOrNone ?? all.Where(g => Holds(g, false) && g != other).First();
        store.Store.Capacity = 200;
        int checkedCases = 0;
        int noes = 0;
        int halfBinds = 0;
        foreach (int foodHeld in new[] { 0, 60, 100 })
        {
            foreach (int giveOther in new[] { 0, 30 })
            {
                foreach (int takeFood in new[] { 0, 40, 100 })
                {
                    foreach (int takeOther in new[] { 0, 50, 120 })
                    {
                        Empty(store);
                        store.Store.Add(food, foodHeld);
                        store.Store.Add(other, 60);
                        var removing = new int[store.Store.Slots];
                        var adding = new int[store.Store.Slots];
                        removing[(int)other] = giveOther;
                        adding[(int)food] = takeFood;
                        adding[(int)other] += takeOther;

                        bool said = store.WouldHoldAll(removing, adding);
                        bool fitsTheRoom = adding.Sum() <= store.Store.FreeSpace + giveOther;
                        Assert.True(giveOther == 0 || store.Store.TryTake(other, giveOther));
                        bool landedAll = true;
                        for (int g = 0; g < adding.Length; g++)
                        {
                            landedAll &= adding[g] == 0 || store.Put((Goods)g, adding[g]) == adding[g];
                        }

                        Assert.True(said == landedAll, $"{kind}: food {foodHeld}, give {giveOther} other, take {takeFood} food and {takeOther} other: said {said}, landed all {landedAll}");
                        checkedCases++;
                        noes += said ? 0 : 1;
                        halfBinds += !said && fitsTheRoom ? 1 : 0;
                    }
                }
            }
        }

        Assert.Equal(54, checkedCases);
        Assert.InRange(noes, 1, checkedCases - 1);
        Assert.True(kind != StoreKind.Cart || halfBinds > 0, "on the cart, the half rule refuses something the room alone would take");

        static void Empty(StoreBuilding store)
        {
            for (int g = 0; g < store.Store.Slots; g++)
            {
                store.Store.TryTake((Goods)g, store.Store[(Goods)g]);
            }
        }
    }
}

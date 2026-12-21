using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ Sheep are bought <b>by hand at the post</b> (Joe, D1046: <i>"There should be a probability that they are available for
/// purchase from a trade boat"</i>; `specs/warm-clothing.md §11.1` 3–4). The post's order for beasts is one per kind —
/// <i>buy up to N sheep</i> fills the barns picked for sheep, up to their pastures' room, as far as what is for sale at the
/// post pays. No order, no sheep: the barn's own ask (W10's call 2, D1040) is gone. Was <c>BarnAskTests</c> (D1040–D1044).
/// The chance a boat carries any is <c>SheepByChanceTests</c>'.
/// </summary>
public sealed class SheepOrderTests
{
    private const int Sheep = 1;

    private static (SimLoop Loop, StoreBuilding Post, InMemoryLogSink Log) APostAwake()
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
        Workplace post = TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        return (loop, loop.World.PostStoreOf(post)!, log);
    }

    /// <summary>A barn of <paramref name="kind"/> on <paramref name="tiles"/> of pasture.</summary>
    private static Workplace ABarn(SimWorld world, int tiles, int? kind)
    {
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, tiles);
        Assert.True(world.SetHerdKind(barn, kind).Allowed);
        return barn;
    }

    /// <summary>
    /// A boat docks next — on the first visit from here whose roll carries sheep (D1046: half the boats do), so these tests
    /// read the order, not the chance.
    /// </summary>
    private static void ABoatDocksNext(SimWorld world, int neighbour = 0)
    {
        while (NameHash.BoatRoll(world.Seed, world.BoatsEverCame, 3 + Sheep, 99) >= world.Config.Animals[Sheep].BoatChancePercent)
        {
            world.BoatsEverCame++;
        }

        world.Boat = new TradeBoat
        {
            NeighbourId = neighbour,
            AppearsAtTick = world.Tick,
            DocksAtTick = world.Tick,
            LeavesAtTick = world.Tick + world.BoatDockTicks,
        };
    }

    /// <summary>A barn's herd and the head walking to it (`holding-pen.md §5.8`, D1345) — what the order bought for it, landed or on the road.</summary>
    private static int Bound(SimWorld world, Workplace barn) => barn.HerdHead + world.WalkingTo(DroveGoal.Barn, barn.Id);

    private static void FirewoodForSale(SimWorld world, StoreBuilding post, int units)
    {
        world.TradeKeep.Set(Goods.Firewood, 0);
        post.Put(Goods.Firewood, units);
    }

    // ---------------------------------------------------------------
    //  The region
    // ---------------------------------------------------------------

    /// <summary>
    /// The hills keep 8 sheep from the season the region wakes (call 9), and the lowlands as many since D1046; the grazing
    /// country keeps none and asks no price.
    /// </summary>
    [Fact]
    public void TheHillsKeepSheepFromTheDayTheRegionWakes()
    {
        SimWorld world = APostAwake().Loop.World;
        Assert.Equal(8, world.NeighbourStocks[0].HeadOf(Sheep));
        Assert.Equal(8, world.NeighbourStocks[1].HeadOf(Sheep));
        Assert.Equal(0, world.NeighbourStocks[2].HeadOf(Sheep));
        Assert.NotNull(world.AskOfAnimals(0, Sheep));
        Assert.Null(world.AskOfAnimals(2, Sheep));
        Assert.Contains("sheep", world.SayTheRegionInBrief()[0], StringComparison.Ordinal);
    }

    /// <summary>⛔ A neighbour's herd after cattle must name an animal the run has, after cattle, once: refused at load.</summary>
    [Fact]
    public void AHerdOfNoKnownKindIsRefused()
    {
        var shipped = ShippedConfig.Load();
        var rows = shipped.Neighbours.ToArray();
        rows[0] = rows[0] with { MakesHerds = new[] { new HerdSize { Animal = 0, Head = 6 } } };
        Assert.Throws<SimConfigException>((shipped with { Neighbours = rows }).Validate);
        rows[0] = rows[0] with { MakesHerds = new[] { new HerdSize { Animal = 9, Head = 6 } } };
        Assert.Throws<SimConfigException>((shipped with { Neighbours = rows }).Validate);
    }

    // ---------------------------------------------------------------
    //  The order
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ An order for sheep at the post fills a sheep barn: the boat leaves sheep up to the order, the pasture's room or what
    /// it carries — paid from the firewood for sale — and says so.
    /// </summary>
    [Fact]
    public void ASheepOrderFillsTheSheepBarn()
    {
        (SimLoop loop, StoreBuilding post, InMemoryLogSink log) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, 40, Sheep);
        Assert.True(world.SetTradeBuyHead(20, Sheep).Allowed);
        Assert.Equal(20, world.TradeBuyHeadOf(Sheep));
        Assert.Null(world.TradeBuyHead);
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        ABoatDocksNext(world);
        int carried = world.CargoOf(world.Boat!).Head[Sheep];
        Assert.InRange(carried, 10, 30);
        int paidFor = Math.Min(800, world.Config.TradeBoatHold) * world.OfferOf(0, Goods.Firewood)!.Value / world.AskOfAnimals(0, Sheep)!.Value;
        Assert.True(paidFor > 0, "the firewood pays for no sheep");

        loop.StepOnce();

        int landed = Math.Min(Math.Min(20, carried), paidFor);
        Assert.Equal(landed, Bound(world, barn));
        Assert.Equal(40 - landed, world.NeighbourStocks[0].HeadOf(Sheep));
        Assert.Contains(log.Entries, e => e.Message.Contains($"{landed} sheep", StringComparison.Ordinal));
    }

    /// <summary>
    /// `holding-pen.md §5.6` (Joe's call 7, *the boat may sell into a pen*): with no barn and a pen, the boat sells sheep up to the
    /// pen's room. ⛔ Found building slice B (D1345): slice A took the order but the boat bought only for a barn's pasture, so with a
    /// pen alone nothing ever came.
    /// </summary>
    [Fact]
    public void TheBoatSellsIntoAPenWithNoBarn()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Pen pen = HoldingPenTests.RaiseAPen(world);
        Assert.True(world.SetTradeBuyHead(20, Sheep).Allowed);
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        ABoatDocksNext(world);

        loop.StepOnce();

        Assert.Equal(10, world.WalkingTo(DroveGoal.Pen, pen.Id) + pen.HeadOf(Sheep)); // the pen's ten, and no more
        Assert.Equal(10, world.HeadKept(Sheep));
        Assert.DoesNotContain(world.Droves, d => d.Goal == DroveGoal.Edge);
    }

    /// <summary>`holding-pen.md §5.6`: penned beasts count against the order — five sheep in a pen and an order for five, the boat sells none.</summary>
    [Fact]
    public void PennedBeastsCountAgainstTheOrder()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        _ = ABarn(world, 40, Sheep); // room for the order, so only the count can stop the boat
        HoldingPenTests.RaiseAPen(world).AddHead(Sheep, 5);
        Assert.True(world.SetTradeBuyHead(5, Sheep).Allowed);
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        ABoatDocksNext(world);
        loop.StepOnce();
        Assert.Equal(5, world.HeadKept(Sheep));
        Assert.Equal(40, world.NeighbourStocks[0].HeadOf(Sheep)); // nothing bought
    }

    /// <summary>§5.8: beasts on the road count as kept — a second boat does not buy again what the first's are walking in with.</summary>
    [Fact]
    public void ASecondBoatDoesNotBuyAgainWhatIsOnTheRoad()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, 40, Sheep);
        Assert.True(world.SetTradeBuyHead(5, Sheep).Allowed);
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        ABoatDocksNext(world);
        loop.StepOnce();
        Assert.Equal(5, world.WalkingTo(DroveGoal.Barn, barn.Id));
        Assert.Equal(0, barn.HerdHead);

        world.Boat = null;
        FirewoodForSale(world, post, 800);
        ABoatDocksNext(world);
        loop.StepOnce();
        Assert.Equal(5, Bound(world, barn));
    }

    /// <summary>
    /// §5.8: a pasture's room counts the head walking to it — with an order past the room, a second boat buys nothing for a pasture its
    /// first boat's beasts are walking to fill, and none is bought only to walk off the valley.
    /// </summary>
    [Fact]
    public void ABoatBuysNothingForRoomTheRoadHasFilled()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, 10, Sheep); // room for a few
        Assert.True(world.SetTradeBuyHead(60, Sheep).Allowed);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        for (int boat = 0; boat < 2; boat++)
        {
            world.Boat = null;
            FirewoodForSale(world, post, 800);
            ABoatDocksNext(world);
            loop.StepOnce();
        }

        Assert.Equal(world.PastureFor(barn), Bound(world, barn));
        Assert.DoesNotContain(world.Droves, d => d.Goal == DroveGoal.Edge);
        Assert.Equal(40 - world.PastureFor(barn), world.NeighbourStocks[0].HeadOf(Sheep));
    }

    /// <summary>The order is a cap across the sheep herds: with 2 kept and an order for 5, the boat leaves 3.</summary>
    [Fact]
    public void TheOrderIsACapAcrossTheFlocks()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, 40, Sheep);
        barn.HerdHead = 2;
        Assert.True(world.SetTradeBuyHead(5, Sheep).Allowed);
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        ABoatDocksNext(world);

        loop.StepOnce();

        Assert.Equal(5, Bound(world, barn));
    }

    /// <summary>
    /// ⭐ The boat says why the barn got none (D1044, re-pointed at the post by D1046): Joe's Hollowmere asked for 38 sheep and
    /// its log said <i>"nobody had asked for anything it carried"</i>. Nothing for sale: the order and where the pay comes
    /// from; too little: that it would not pay.
    /// </summary>
    [Theory]
    [InlineData(0, "the post's order asked for sheep, but the post held nothing")]
    [InlineData(3, "the post's order asked for sheep, but what was left at the post to sell would not pay for one")]
    public void ABoatThatBringsNoSheepSaysWhyTheBarnGotNone(int firewood, string said)
    {
        (SimLoop loop, StoreBuilding post, InMemoryLogSink log) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, 40, Sheep);
        Assert.True(world.SetTradeBuyHead(20, Sheep).Allowed);
        if (firewood > 0)
        {
            FirewoodForSale(world, post, firewood);
        }

        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        ABoatDocksNext(world);
        Assert.True(world.CargoOf(world.Boat!).Head[Sheep] > 0);

        loop.StepOnce();

        Assert.Equal(0, Bound(world, barn));
        Assert.Contains(log.Entries, e => e.Message.Contains(said, StringComparison.Ordinal));
        Assert.DoesNotContain(log.Entries, e => e.Message.Contains("nobody had asked", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ Nothing unordered (D1046): a fenced sheep pasture with no order gets no sheep, and an order for cattle buys none;
    /// the boat's flock is untouched.
    /// </summary>
    [Theory]
    [InlineData("no order")]
    [InlineData("a cattle order")]
    public void NoSheepWithoutASheepOrder(string why)
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, 40, Sheep);
        barn.FenceStands = true;
        Workplace cattle = ABarn(world, 40, 0);
        if (why == "a cattle order")
        {
            Assert.True(world.SetTradeBuyHead(20).Allowed);
        }

        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        world.NeighbourStocks[0].Animals = 0;                 // no cattle aboard either
        ABoatDocksNext(world);

        loop.StepOnce();

        Assert.Equal(0, Bound(world, barn));
        Assert.Equal(0, Bound(world, cattle));
        Assert.Equal(40, world.NeighbourStocks[0].HeadOf(Sheep));
    }

    /// <summary>
    /// Sheep land only in sheep barns, and every sheep bought lands: a cattle barn with room beside them (first in id order)
    /// takes none, and its room is never counted as room for sheep.
    /// </summary>
    [Fact]
    public void SheepLandOnlyInSheepBarnsAndNoneAreLost()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace cattle = ABarn(world, 40, 0);
        Workplace sheep = ABarn(world, 10, Sheep);
        Assert.True(cattle.Id < sheep.Id);
        Assert.True(world.SetTradeBuyHead(30, Sheep).Allowed);
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        world.NeighbourStocks[0].Animals = 0;
        ABoatDocksNext(world);

        loop.StepOnce();

        Assert.Equal(0, Bound(world, cattle));
        Assert.Equal(5, Bound(world, sheep));
        Assert.Equal(40 - 5, world.NeighbourStocks[0].HeadOf(Sheep));
    }

    /// <summary>
    /// ⛔ The order is refused with no barn picked for sheep — the refusal names the barn's card — and allowed once one is.
    /// Cattle's refusal is as it always was. Null clears either, always.
    /// </summary>
    [Fact]
    public void ASheepOrderIsRefusedWithNoSheepBarn()
    {
        SimWorld world = APostAwake().Loop.World;
        PlacementVerdict none = world.SetTradeBuyHead(5, Sheep);
        Assert.False(none.Allowed);
        Assert.Contains("pick sheep on a barn's card", none.Reason, StringComparison.Ordinal);
        Assert.Contains("pasture", world.SetTradeBuyHead(5).Reason, StringComparison.Ordinal);

        Workplace cattle = ABarn(world, 40, 0);
        Assert.True(world.SetTradeBuyHead(5).Allowed);
        Assert.False(world.SetTradeBuyHead(5, Sheep).Allowed);
        Assert.True(world.SetHerdKind(cattle, Sheep).Allowed);
        Assert.True(world.SetTradeBuyHead(5, Sheep).Allowed);
        Assert.True(world.SetTradeBuyHead(null, Sheep).Allowed);
        Assert.Null(world.TradeBuyHeadOf(Sheep));
        Assert.False(world.SetTradeBuyHead(5, 9).Allowed);
    }

    /// <summary>
    /// ⭐ Paid only from what is for sale (D595): with nothing set to sell nothing comes; with a little, as many sheep as it
    /// pays for at the hills' ask.
    /// </summary>
    [Fact]
    public void TheSheepArePaidOnlyFromWhatIsForSale()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, 40, Sheep);
        Assert.True(world.SetTradeBuyHead(20, Sheep).Allowed);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        post.Put(Goods.Firewood, 800);                         // at the post, but not for sale
        ABoatDocksNext(world);
        loop.StepOnce();
        Assert.Equal(0, Bound(world, barn));

        int ask = world.AskOfAnimals(0, Sheep)!.Value;
        int offer = world.OfferOf(0, Goods.Firewood)!.Value;
        post.Store.TakeAll(Goods.Firewood);
        FirewoodForSale(world, post, (ask * 3 / offer) + 1);  // enough for three, not four
        world.Boat = null;
        ABoatDocksNext(world);
        Assert.True(world.CargoOf(world.Boat!).Head[Sheep] >= 4);
        loop.StepOnce();
        Assert.Equal(3, Bound(world, barn));
    }

    /// <summary>
    /// ⛔ The cattle a boat carries are salted as they were when beasts first sailed (20, the goods' count then) — so a good
    /// added since, as W10's wool is, moves no cattle cargo; sheep salt apart from every good, on the boats their roll gives.
    /// </summary>
    [Fact]
    public void TheCattleCargoIsSaltedAsItAlwaysWas()
    {
        SimWorld world = APostAwake().Loop.World;
        world.NeighbourStocks[0].Animals = 400;
        world.NeighbourStocks[0].SetHeadOf(Sheep, 400);
        ABoatDocksNext(world);
        for (int visit = 0; visit < 30; visit++)
        {
            world.BoatsEverCame = visit;
            (_, int[] head) = world.CargoOf(world.Boat!);
            Assert.Equal(400 * NameHash.CargoShare(world.Seed, visit, 20, 25, 75) / 100, head[0]);
            bool carries = NameHash.BoatRoll(world.Seed, visit, 3 + Sheep, 99) < world.Config.Animals[Sheep].BoatChancePercent;
            Assert.Equal(carries ? 400 * NameHash.CargoShare(world.Seed, visit, 1001, 25, 75) / 100 : 0, head[Sheep]);
        }
    }

    // ---------------------------------------------------------------
    //  Tied up (Joe, D1051: "Any day it's tied up")
    // ---------------------------------------------------------------

    /// <summary>The boat ties up with no order set and firewood for sale: nothing is bought, and it remembers what is aboard.</summary>
    private static (SimLoop Loop, SimWorld World, StoreBuilding Post, InMemoryLogSink Log, Workplace Barn, int Carried) TiedUpWithNoOrder(int kind, int firewood = 800, int tiles = 80)
    {
        (SimLoop loop, StoreBuilding post, InMemoryLogSink log) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, tiles, kind);
        if (firewood > 0)
        {
            FirewoodForSale(world, post, firewood);
        }

        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        world.NeighbourStocks[0].Animals = 40;
        ABoatDocksNext(world);
        int carried = world.CargoOf(world.Boat!).Head[kind];
        Assert.True(carried > 0);

        loop.StepOnce();

        Assert.True(world.BoatIsDocked);
        Assert.Equal(0, Bound(world, barn));
        Assert.Equal(carried, world.Boat!.HeadLeftAboard![kind]);
        return (loop, world, post, log, barn, carried);
    }

    /// <summary>
    /// ⭐ An order set while the boat is tied up buys from it at once (D1051) — up to the order, the room and what is aboard, as
    /// far as what is for sale pays — and says what it took and left. Every kind: sheep, and cattle in the same row.
    /// </summary>
    [Theory]
    [InlineData(Sheep)]
    [InlineData(0)]
    public void AnOrderSetWhileTheBoatIsTiedUpBuysFromIt(int kind)
    {
        (_, SimWorld world, StoreBuilding post, InMemoryLogSink log, Workplace barn, int carried) = TiedUpWithNoOrder(kind);
        int firewood = post.Store[Goods.Firewood];
        int ask = world.AskOfAnimals(0, kind)!.Value;
        int paidFor = Math.Min(firewood, world.Config.TradeBoatHold) * world.OfferOf(0, Goods.Firewood)!.Value / ask;
        int expected = Math.Min(Math.Min(5, carried), paidFor);
        Assert.True(expected > 0, "the firewood pays for none");

        PlacementVerdict said = world.SetTradeBuyHead(5, kind);

        Assert.True(said.Allowed);
        Assert.Contains("tied up at the post, took", said.Warning, StringComparison.Ordinal);
        Assert.Equal(expected, Bound(world, barn));
        Assert.Equal(carried - expected, world.Boat!.HeadLeftAboard![kind]);
        Assert.True(post.Store[Goods.Firewood] < firewood, "nothing was taken to pay");
        Assert.Contains(log.Entries, e => e.Message.Contains("tied up at the post, took", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⛔ No beast is sold twice: whatever the order is raised to while it is tied up, what landed and what is left aboard add up
    /// to what it carried, and the neighbour's flock loses exactly what landed.
    /// </summary>
    [Fact]
    public void ATiedUpBoatSellsNoBeastTwice()
    {
        (_, SimWorld world, StoreBuilding post, _, Workplace barn, int carried) = TiedUpWithNoOrder(Sheep, firewood: 4000);
        for (int order = 2; order <= 60; order += 7)
        {
            world.SetTradeBuyHead(order, Sheep);
            post.Put(Goods.Firewood, 400);                    // more for sale each time, so the pay is never what stops it
            Assert.Equal(carried, Bound(world, barn) + world.Boat!.HeadLeftAboard![Sheep]);
            Assert.Equal(40 - Bound(world, barn), world.NeighbourStocks[0].HeadOf(Sheep));
        }

        Assert.Equal(Math.Min(carried, world.PastureFor(barn)), Bound(world, barn));
    }

    /// <summary>⛔ A tied-up boat lands no more than the pastures have room for; the rest stay aboard.</summary>
    [Fact]
    public void ATiedUpBoatLandsNoMoreThanThePastureHolds()
    {
        int oneHead = ShippedConfig.Established().Animals[Sheep].PastureTilesPerHead;
        (_, SimWorld world, _, _, Workplace barn, int carried) = TiedUpWithNoOrder(Sheep, firewood: 4000, tiles: oneHead);
        Assert.Equal(1, world.PastureFor(barn));
        Assert.True(carried > 1, $"the boat carries {carried}, so the room cannot bind");

        Assert.True(world.SetTradeBuyHead(10, Sheep).Allowed);

        Assert.Equal(1, Bound(world, barn));
        Assert.Equal(carried - 1, world.Boat!.HeadLeftAboard![Sheep]);
    }

    /// <summary>With nothing for sale the order still stands, nothing lands, and the verdict says why.</summary>
    [Fact]
    public void ATiedUpBoatPaidWithNothingSaysWhy()
    {
        (_, SimWorld world, _, _, Workplace barn, _) = TiedUpWithNoOrder(Sheep, firewood: 0);
        PlacementVerdict said = world.SetTradeBuyHead(5, Sheep);
        Assert.True(said.Allowed);
        Assert.Equal(5, world.TradeBuyHeadOf(Sheep));
        Assert.Contains("the post holds nothing", said.Warning, StringComparison.Ordinal);
        Assert.Equal(0, Bound(world, barn));
    }

    /// <summary>⛔ Before it ties up the order waits for the docking sale; once it has left, the order waits for the next boat.</summary>
    [Fact]
    public void NothingIsBoughtBeforeItTiesUpOrAfterItLeaves()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = ABarn(world, 80, Sheep);
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        ABoatDocksNext(world);
        world.Boat = world.Boat! with { DocksAtTick = world.Tick + 5, LeavesAtTick = world.Tick + 5 + world.BoatDockTicks };
        PlacementVerdict early = world.SetTradeBuyHead(5, Sheep);
        Assert.Equal(string.Empty, early.Warning);
        Assert.Equal(0, Bound(world, barn));
        Assert.Null(world.Boat!.HeadLeftAboard);
        Assert.True(world.SetTradeBuyHead(null, Sheep).Allowed);

        while (!world.BoatIsDocked)
        {
            loop.StepOnce();
        }

        Assert.True(world.SendTheBoatOn().Allowed);
        loop.StepOnce();
        Assert.False(world.BoatIsDocked);
        PlacementVerdict late = world.SetTradeBuyHead(5, Sheep);
        Assert.Equal(string.Empty, late.Warning);
        Assert.Equal(0, Bound(world, barn));
    }

    /// <summary>
    /// What is left aboard is a fact: hashed while set, saved and loaded; a tied-up boat from a save before D1051 has none to
    /// sell, and an order then buys nothing until the next boat.
    /// </summary>
    [Fact]
    public void WhatIsLeftAboardIsHashedAndSaved()
    {
        (SimLoop loop, SimWorld world, _, _, Workplace barn, int carried) = TiedUpWithNoOrder(Sheep);
        ulong before = StateHash.Compute(world);
        world.Boat!.HeadLeftAboard![Sheep] -= 1;
        Assert.NotEqual(before, StateHash.Compute(world));
        world.Boat!.HeadLeftAboard![Sheep] += 1;
        Assert.Equal(before, StateHash.Compute(world));

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal(carried, loaded.World.Boat!.HeadLeftAboard![Sheep]);
        Assert.Equal(before, StateHash.Compute(loaded.World));

        JsonObject old = JsonNode.Parse(SaveFile.TextOf(document))!.AsObject();
        Assert.True(old["world"]!["boat"]!.AsObject().Remove("head_left_aboard"));
        SimLoop fromBefore = SaveGame.Load(old, world.Config, null);
        Assert.Null(fromBefore.World.Boat!.HeadLeftAboard);
        Assert.Equal(string.Empty, fromBefore.World.SetTradeBuyHead(5, Sheep).Warning);
        Assert.Equal(0, fromBefore.World.Workplaces.Single(w => w.Id == barn.Id).HerdHead);
    }

    // ---------------------------------------------------------------
    //  The hash and the save
    // ---------------------------------------------------------------

    /// <summary>
    /// The sheep order is a fact, hashed and saved only when set, apart from cattle's; the hills' flock is hashed and saved; a
    /// save from before sheep finds the river neighbours keeping their flocks at their size; ⭐ a save from W10's barn ask
    /// (<c>not_asking_the_boats</c>, D1040–D1045) loads, the key read by nobody.
    /// </summary>
    [Fact]
    public void TheSheepOrderAndTheFlocksAreHashedAndSaved()
    {
        (SimLoop loop, _, _) = APostAwake();
        SimWorld world = loop.World;
        ABarn(world, 40, Sheep);
        ulong none = StateHash.Compute(world);
        Assert.True(world.SetTradeBuyHead(5, Sheep).Allowed);
        ulong ordered = StateHash.Compute(world);
        Assert.NotEqual(none, ordered);
        Assert.True(world.SetTradeBuyHead(0, Sheep).Allowed);
        Assert.NotEqual(ordered, StateHash.Compute(world));   // none and nought are different orders
        Assert.True(world.SetTradeBuyHead(5, Sheep).Allowed);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 3);
        ulong fewer = StateHash.Compute(world);
        Assert.NotEqual(ordered, fewer);

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.Equal(5, loaded.World.TradeBuyHeadOf(Sheep));
        Assert.Null(loaded.World.TradeBuyHead);
        Assert.Equal(3, loaded.World.NeighbourStocks[0].HeadOf(Sheep));
        Assert.Equal(fewer, StateHash.Compute(loaded.World));

        JsonObject old = JsonNode.Parse(SaveFile.TextOf(document))!.AsObject();
        foreach (JsonNode? n in old["world"]!["neighbours"]!.AsArray())
        {
            Assert.True(n!.AsObject().Remove("herds"));
        }

        foreach (JsonNode? w in old["world"]!["workplaces"]!.AsArray())
        {
            w!.AsObject()["not_asking_the_boats"] = true;      // W10's ask, switched off, as a save of D1040–D1045 holds it
        }

        Assert.True(old["world"]!.AsObject().Remove("trade_buy_heads_after_cattle"));
        SimLoop fromBefore = SaveGame.Load(old, world.Config, null);
        Assert.Equal(8, fromBefore.World.NeighbourStocks[0].HeadOf(Sheep));
        Assert.Equal(8, fromBefore.World.NeighbourStocks[1].HeadOf(Sheep)); // the lowlands' flock since D1046, at its size
        Assert.Equal(0, fromBefore.World.NeighbourStocks[2].HeadOf(Sheep));
        Assert.Null(fromBefore.World.TradeBuyHeadOf(Sheep));

        Assert.True(world.SetTradeBuyHead(null, Sheep).Allowed);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 8);
        Assert.Equal(none, StateHash.Compute(world));
    }
}

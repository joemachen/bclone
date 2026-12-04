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
/// ⭐ W10 step 2 (`specs/warm-clothing.md §5.2`, §7): <b>the boats per kind, and the barn asks for its own</b>. The hills keep
/// sheep beside their cattle; a barn with its kind picked, its fence up and room on its pasture asks the boats — on by
/// default, switched off on its card — and each boat brings up to that room in that kind, as far as what is for sale at
/// the post pays. The post's order for cattle stays as it was, a cap across the cattle herds (<c>TradeBoatTests</c>).
/// D1037 found why it matters: every one of Joe's hall villages has a fenced, empty barn, because the order was on the post.
/// </summary>
public sealed class BarnAskTests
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

    /// <summary>A barn of <paramref name="kind"/> on <paramref name="tiles"/> of pasture, its fence posed standing (FenceTests own the fence).</summary>
    private static Workplace AFencedBarn(SimWorld world, int tiles, int? kind)
    {
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, tiles);
        Assert.True(world.SetHerdKind(barn, kind).Allowed);
        barn.FenceStands = true;
        return barn;
    }

    /// <summary>
    /// A boat docks next — on the first visit from here whose roll carries sheep (D1046: half the boats do), so these tests
    /// keep reading the ask, not the chance (<c>SheepByChanceTests</c> owns the chance).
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
    //  The ask
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A fenced sheep barn asks with nobody touching the post's order, and the boat from the hills leaves sheep up to its
    /// pasture's room or what it carries — paid from the firewood for sale — and says so.
    /// </summary>
    [Fact]
    public void AFencedSheepBarnIsFilledByTheBoatWithNoOrderAtThePost()
    {
        (SimLoop loop, StoreBuilding post, InMemoryLogSink log) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = AFencedBarn(world, 40, Sheep);
        Assert.True(world.AsksTheBoats(barn));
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
        Assert.Equal(landed, barn.HerdHead);
        Assert.Equal(40 - landed, world.NeighbourStocks[0].HeadOf(Sheep));
        Assert.Contains(log.Entries, e => e.Message.Contains($"{landed} sheep", StringComparison.Ordinal));
        Assert.Equal(landed < 20, world.AsksTheBoats(barn));
    }

    /// <summary>
    /// ⭐ The boat says why the barn got none (D1044): Joe's Hollowmere asked for 38 sheep and its log said <i>"nobody had asked
    /// for anything it carried"</i>. Nothing for sale: the ask and where the pay comes from; too little: that it would not pay.
    /// </summary>
    [Theory]
    [InlineData(0, "the barns asked for sheep, but the post held nothing")]
    [InlineData(3, "the barns asked for sheep, but what was left at the post to sell would not pay for one")]
    public void ABoatThatBringsNoSheepSaysWhyTheBarnGotNone(int firewood, string said)
    {
        (SimLoop loop, StoreBuilding post, InMemoryLogSink log) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = AFencedBarn(world, 40, Sheep);
        if (firewood > 0)
        {
            FirewoodForSale(world, post, firewood);
        }

        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        ABoatDocksNext(world);
        Assert.True(world.CargoOf(world.Boat!).Head[Sheep] > 0);

        loop.StepOnce();

        Assert.Equal(0, barn.HerdHead);
        Assert.Contains(log.Entries, e => e.Message.Contains(said, StringComparison.Ordinal));
        Assert.DoesNotContain(log.Entries, e => e.Message.Contains("nobody had asked", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ Nothing unasked (calls 2 and 3): a barn never picked, one whose fence is not up, and one switched off get no beast; a
    /// cattle barn asking gets no sheep; the boat's flock is untouched.
    /// </summary>
    [Theory]
    [InlineData("unpicked")]
    [InlineData("unfenced")]
    [InlineData("off")]
    [InlineData("cattle")]
    public void ABarnThatDoesNotAskForSheepGetsNone(string why)
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = AFencedBarn(world, 40, why switch { "unpicked" => null, "cattle" => 0, _ => Sheep });
        if (why == "unfenced")
        {
            barn.FenceStands = false;
        }

        if (why == "off")
        {
            Assert.True(world.SetAskTheBoats(barn, false).Allowed);
        }

        Assert.Equal(why == "cattle", world.AsksTheBoats(barn));
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        world.NeighbourStocks[0].Animals = 0;                 // no cattle aboard either
        ABoatDocksNext(world);

        loop.StepOnce();

        Assert.Equal(0, barn.HerdHead);
        Assert.Equal(40, world.NeighbourStocks[0].HeadOf(Sheep));
    }

    /// <summary>
    /// Sheep land only in sheep barns, and every sheep bought lands: a cattle barn asking beside them (first in id order, with
    /// room) takes none, and its room is never counted as room for sheep.
    /// </summary>
    [Fact]
    public void SheepLandOnlyInSheepBarnsAndNoneAreLost()
    {
        (SimLoop loop, StoreBuilding post, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace cattle = AFencedBarn(world, 40, 0);
        Workplace sheep = AFencedBarn(world, 10, Sheep);
        Assert.True(cattle.Id < sheep.Id);
        Assert.True(world.AsksTheBoats(cattle) && world.AsksTheBoats(sheep));
        Assert.Equal(5, world.RoomAskedFor(Sheep));
        FirewoodForSale(world, post, 800);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        world.NeighbourStocks[0].Animals = 0;
        ABoatDocksNext(world);

        loop.StepOnce();

        Assert.Equal(0, cattle.HerdHead);
        Assert.Equal(5, sheep.HerdHead);
        Assert.Equal(40 - 5, world.NeighbourStocks[0].HeadOf(Sheep));
    }

    /// <summary>
    /// A barn asks only while its pasture has room: a full one asks for nothing, and one over its room (a cull owed) takes
    /// nothing off another barn's asked room.
    /// </summary>
    [Fact]
    public void ABarnAsksOnlyWhileItsPastureHasRoom()
    {
        SimWorld world = APostAwake().Loop.World;
        Workplace over = AFencedBarn(world, 10, Sheep);
        Workplace room = AFencedBarn(world, 10, Sheep);
        over.HerdHead = world.PastureFor(over) + 2;
        Assert.False(world.AsksTheBoats(over));
        Assert.Equal(5, world.RoomAskedFor(Sheep));
        room.HerdHead = world.PastureFor(room);
        Assert.False(world.AsksTheBoats(room));
        Assert.Equal(0, world.RoomAskedFor(Sheep));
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
        Workplace barn = AFencedBarn(world, 40, Sheep);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 40);
        post.Put(Goods.Firewood, 800);                         // at the post, but not for sale
        ABoatDocksNext(world);
        loop.StepOnce();
        Assert.Equal(0, barn.HerdHead);

        int ask = world.AskOfAnimals(0, Sheep)!.Value;
        int offer = world.OfferOf(0, Goods.Firewood)!.Value;
        post.Store.TakeAll(Goods.Firewood);
        FirewoodForSale(world, post, (ask * 3 / offer) + 1);  // enough for three, not four
        world.Boat = null;
        ABoatDocksNext(world);
        Assert.True(world.CargoOf(world.Boat!).Head[Sheep] >= 4);
        loop.StepOnce();
        Assert.Equal(3, barn.HerdHead);
    }

    /// <summary>
    /// ⛔ The cattle a boat carries are salted as they were when beasts first sailed (20, the goods' count then) — so a good
    /// added since, as W10's wool is, moves no cattle cargo; sheep salt apart from every good.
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
    //  The hash and the save
    // ---------------------------------------------------------------

    /// <summary>
    /// The ask off is a fact, hashed and saved only when off; the hills' flock is hashed and saved; a save from before
    /// sheep, read where the region is awake, finds the hills keeping their flock at its size.
    /// </summary>
    [Fact]
    public void TheAskAndTheFlocksAreHashedAndSaved()
    {
        (SimLoop loop, _, _) = APostAwake();
        SimWorld world = loop.World;
        Workplace barn = AFencedBarn(world, 40, Sheep);
        ulong on = StateHash.Compute(world);
        Assert.True(world.SetAskTheBoats(barn, false).Allowed);
        ulong off = StateHash.Compute(world);
        Assert.NotEqual(on, off);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 3);
        ulong fewer = StateHash.Compute(world);
        Assert.NotEqual(off, fewer);

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimLoop loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, null);
        Assert.True(loaded.World.Workplaces.Single(w => w.Id == barn.Id).NotAskingTheBoats);
        Assert.Equal(3, loaded.World.NeighbourStocks[0].HeadOf(Sheep));
        Assert.Equal(fewer, StateHash.Compute(loaded.World));

        JsonObject old = JsonNode.Parse(SaveFile.TextOf(document))!.AsObject();
        foreach (JsonNode? n in old["world"]!["neighbours"]!.AsArray())
        {
            Assert.True(n!.AsObject().Remove("herds"));
        }

        SimLoop fromBefore = SaveGame.Load(old, world.Config, null);
        Assert.Equal(8, fromBefore.World.NeighbourStocks[0].HeadOf(Sheep));
        Assert.Equal(8, fromBefore.World.NeighbourStocks[1].HeadOf(Sheep)); // the lowlands' flock since D1046, at its size
        Assert.Equal(0, fromBefore.World.NeighbourStocks[2].HeadOf(Sheep));

        Assert.True(world.SetAskTheBoats(barn, true).Allowed);
        world.NeighbourStocks[0].SetHeadOf(Sheep, 8);
        Assert.Equal(on, StateHash.Compute(world));
    }
}

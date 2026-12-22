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
/// ⭐ Trade step 4 (`trade-economy.md §6`, D1363): towns remember — Joe's <i>"towns that buy a good should get saturated and
/// remember"</i>. A want is used up at its own, slower pace (<c>region_wants_seasons_to_forget</c>), the offer for it can fall to
/// <c>trade_offer_floor_percent</c> of its worth, each town keeps its own count, and every offer says why it is what it is. The
/// mechanism is tested here on the spec's proposed numbers (20 seasons, 25 %) whatever the data ships, so a later tuning of the
/// numbers cannot pass for a broken mechanism.
/// </summary>
public sealed class TownsThatRememberTests
{
    private const int Hills = 0;    // up the river: wants firewood, 200 of it
    private const int Overland = 2; // wants firewood too, 200 of it

    private static SimLoop AwakeRegion(int forget = 20, int floor = 25)
    {
        SimConfig config = ShippedConfig.Established() with { RegionWantsSeasonsToForget = forget, TradeOfferFloorPercent = floor };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        TradeTests.RaiseAPost(loop.World);
        while (loop.World.RegionAwakeSince == 0)
        {
            loop.StepOnce();
        }

        Assert.Equal(200, SizeOf(loop.World, Hills));
        Assert.Equal(200, SizeOf(loop.World, Overland));
        return loop;
    }

    private static int SizeOf(SimWorld world, int town) =>
        world.Config.Neighbours[town].Wants.First(w => w.Goods == Goods.Firewood).Amount;

    private static int Firewood(SimWorld world, int town) => world.NeighbourStocks[town].Held[(int)Goods.Firewood];

    private static int WorthOfFirewood(SimWorld world) => world.GoodsCatalog[Goods.Firewood].TradeWorth * 100;

    /// <summary>Steps through the next season's first tick — the tick the region steps on — and stops just after it.</summary>
    private static void ToTheNextSeason(SimLoop loop)
    {
        do
        {
            loop.StepOnce();
        }
        while (!(loop.World.Clock.DayOfSeason == 1 && loop.World.Tick % (ulong)loop.World.Config.TicksPerDay == 0));

        loop.StepOnce(); // the turn's own tick, where TendTheRegion runs
    }

    /// <summary>
    /// A heavy sale is still felt two years on — a boat's gap — under the slower forgetting, where the old pace (8 seasons) had the
    /// town hungry again by then.
    /// </summary>
    [Fact]
    public void AHeavySaleIsFeltByTheNextBoat()
    {
        foreach ((int forget, bool stillCheap) in new[] { (20, true), (8, false) })
        {
            SimLoop loop = AwakeRegion(forget);
            SimWorld world = loop.World;
            // Sold twice its size. ⚠️ Half again (300) until D1371: with prices whole, 220 left after two years wants it 90%, and
            // 4 × 90% = 3.6 is 4 to the nearest whole — the memory is still there, too faint to move a whole price.
            world.NeighbourStocks[Hills].Held[(int)Goods.Firewood] = 400;
            Assert.True(world.OfferOf(Hills, Goods.Firewood) < WorthOfFirewood(world), "the premise: a heavy sale lowers the offer");

            for (int s = 0; s < 8; s++)
            {
                ToTheNextSeason(loop);
            }

            Assert.Equal(stillCheap, world.OfferOf(Hills, Goods.Firewood) < WorthOfFirewood(world));
        }
    }

    /// <summary>The offer falls to a quarter of its worth at most — never to nothing — while the asking price keeps its half.</summary>
    [Fact]
    public void TheOfferFallsNoLowerThanAQuarterAndTheAskKeepsItsHalf()
    {
        SimWorld world = AwakeRegion().World;
        int worth = WorthOfFirewood(world);
        foreach (int held in new[] { 350, 380, 400 })
        {
            world.NeighbourStocks[Hills].Held[(int)Goods.Firewood] = held;
            Assert.Equal(worth / 4, world.OfferOf(Hills, Goods.Firewood));
        }

        world.NeighbourStocks[Hills].Held[(int)Goods.Firewood] = 300;
        Assert.Equal(worth / 2, world.OfferOf(Hills, Goods.Firewood)); // half again its size: half, as before, on the way down

        Goods made = world.Config.Neighbours[Hills].Makes[0].Goods;
        world.NeighbourStocks[Hills].Held[(int)made] = world.Config.Neighbours[Hills].Makes[0].Amount * 2;
        Assert.Equal(world.GoodsCatalog[made].TradeWorth * 100 / 2, world.AskOf(Hills, made));
    }

    /// <summary>A town buried in firewood and then left alone wants it again at its full worth in five years, and not in four.</summary>
    [Fact]
    public void ARestedTownClimbsBackInFiveYears()
    {
        SimLoop loop = AwakeRegion();
        SimWorld world = loop.World;
        world.NeighbourStocks[Hills].Held[(int)Goods.Firewood] = 400;
        int seasons = 0;
        while (world.OfferOf(Hills, Goods.Firewood) < WorthOfFirewood(world))
        {
            ToTheNextSeason(loop);
            seasons++;
            Assert.True(seasons <= 20, $"still under its worth after {seasons} seasons");
        }

        Assert.True(seasons > 16, $"back at its worth in {seasons} seasons — the town forgot within four years");
    }

    /// <summary>A sale to the hills leaves the overland town's count and offer as they were: each town remembers only its own.</summary>
    [Fact]
    public void EachTownRemembersOnlyWhatItWasSold()
    {
        SimWorld world = AwakeRegion().World;
        StoreBuilding post = world.TheOpenPost()!;
        world.TradeKeep.Set(Goods.Firewood, 0);
        Assert.Equal(300, post.Put(Goods.Firewood, 300));
        Goods made = world.Config.Neighbours[Hills].Makes.First(m => world.AskOf(Hills, m.Goods) is > 0).Goods;
        var aboard = new int[post.Store.Slots];
        aboard[(int)made] = 50;
        world.Boat = new TradeBoat
        {
            NeighbourId = Hills,
            AppearsAtTick = world.Tick - 1,
            DocksAtTick = world.Tick - 1,
            LeavesAtTick = world.Tick + world.BoatDockTicks,
            GoodsLeftAboard = aboard,
            HeadLeftAboard = new int[world.Config.Animals.Count],
        };

        int hillsBefore = Firewood(world, Hills), overlandBefore = Firewood(world, Overland);
        int? overlandOffer = world.OfferOf(Overland, Goods.Firewood);
        int pay = (int)(((long)world.AskOf(Hills, made)!.Value * 10) + world.OfferOf(Hills, Goods.Firewood)!.Value - 1) / world.OfferOf(Hills, Goods.Firewood)!.Value;
        PlacementVerdict said = world.TradeByHand(new Dictionary<Goods, int> { [Goods.Firewood] = pay }, new Dictionary<Goods, int> { [made] = 10 });
        Assert.True(said.Allowed, said.Reason);

        Assert.Equal(hillsBefore + pay, Firewood(world, Hills));
        Assert.Equal(overlandBefore, Firewood(world, Overland));
        Assert.Equal(overlandOffer, world.OfferOf(Overland, Goods.Firewood));
    }

    /// <summary>The shipped data and the C# defaults carry the measured numbers alike (`ZzTradeMemory`, D1363): twenty seasons, a quarter.</summary>
    [Fact]
    public void TheMeasuredNumbersShipInTheDataAndTheDefaults()
    {
        foreach (SimConfig config in new[] { ShippedConfig.Load(), new SimConfig() })
        {
            Assert.Equal(20, config.RegionWantsSeasonsToForget);
            Assert.Equal(25, config.TradeOfferFloorPercent);
            Assert.Equal(8, config.RegionSeasonsToRecover); // the makes keep their pace
        }
    }

    /// <summary>Every offer says why: short, at its fill, sold to and remembering, buried — and the sum beneath it.</summary>
    [Fact]
    public void EveryOfferSaysWhy()
    {
        SimWorld world = AwakeRegion().World;
        string town = world.NeighbourName(Hills);
        int worth = WorthOfFirewood(world);
        foreach ((int held, string words) in new[]
        {
            (0, $"{town} is short of firewood: {SimWorld.SayWorth(2 * worth)} each, not {SimWorld.SayWorth(worth)}."),
            (200, $"{town} has its fill of firewood: {SimWorld.SayWorth(worth)} each."),
            (300, $"{town} still holds 300 of your firewood, from this season: {SimWorld.SayWorth(worth / 2)} each, not {SimWorld.SayWorth(worth)}."),
            (400, $"{town} is buried in your firewood: {SimWorld.SayWorth(worth / 4)} each, the least it will give."),
        })
        {
            world.NeighbourStocks[Hills].Held[(int)Goods.Firewood] = held;
            int offer = world.OfferOf(Hills, Goods.Firewood)!.Value;
            int percent = offer * 100 / worth;
            Assert.Equal($"{words}\nworth {SimWorld.SayWorth(worth)} × wants it {percent}% = {SimWorld.SayWorth(offer)}", world.SayTheOffer(Hills, Goods.Firewood));
        }

        Assert.Null(world.SayTheOffer(Hills, world.Config.Neighbours[Hills].Makes[0].Goods)); // it makes that, it does not want it

        // The region window says it too, once the village sells firewood and buys something: the sentence, not the sum.
        world.NeighbourStocks[Hills].Held[(int)Goods.Firewood] = 300;
        string hillsSay = world.SayTheRegion()[Hills].Words;
        Assert.DoesNotContain("still holds 300", hillsSay, StringComparison.Ordinal);
        Assert.True(world.SetTradeKeep(Goods.Firewood, 0).Allowed);
        Assert.True(world.SetTradeBuy(world.Config.Neighbours[Hills].Makes[0].Goods, 100).Allowed);
        hillsSay = world.SayTheRegion()[Hills].Words;
        Assert.Contains($"{town} still holds 300 of your firewood, from this season: {SimWorld.SayWorth(worth / 2)} each, not {SimWorld.SayWorth(worth)}.", hillsSay, StringComparison.Ordinal);
        Assert.DoesNotContain("wants it", hillsSay, StringComparison.Ordinal);

        // Every want of every town has its sentence, at every fill.
        for (int n = 0; n < world.Config.Neighbours.Count; n++)
        {
            foreach (MaterialCost wanted in world.Config.Neighbours[n].Wants)
            {
                foreach (int fill in new[] { 0, 1, 2, 3, 4 })
                {
                    world.NeighbourStocks[n].Held[(int)wanted.Goods] = wanted.Amount * fill / 2;
                    Assert.Contains($"= {SimWorld.SayWorth(world.OfferOf(n, wanted.Goods)!.Value)}", world.SayTheOffer(n, wanted.Goods)!, StringComparison.Ordinal);
                }
            }
        }
    }

    /// <summary>
    /// The season a want last stood within its size is kept while it is over: stamped at the turn after the sale, said as the
    /// time since, saved, hashed, and cleared once the town is back within its size.
    /// </summary>
    [Fact]
    public void TheTownKeepsWhenItWasLastWithinItsSize()
    {
        SimLoop loop = AwakeRegion();
        SimWorld world = loop.World;
        NeighbourStock hills = world.NeighbourStocks[Hills];
        hills.Held[(int)Goods.Firewood] = 330; // over its size, above the floor (350): the sentence tells the time
        Assert.Equal(0, hills.OverSince[(int)Goods.Firewood]);

        ToTheNextSeason(loop);
        int stamp = hills.OverSince[(int)Goods.Firewood];
        int season = (int)(world.Tick / (ulong)world.Config.TicksPerSeason) + 1;
        Assert.Equal(season - 1, stamp); // the sale was last season
        Assert.Contains("from last season", world.SayTheOffer(Hills, Goods.Firewood)!, StringComparison.Ordinal);

        for (int s = 0; s < 3; s++)
        {
            ToTheNextSeason(loop);
        }

        Assert.Contains("from this past year", world.SayTheOffer(Hills, Goods.Firewood)!, StringComparison.Ordinal); // four seasons over
        for (int s = 0; s < 4; s++) // eight seasons over: two years, the edge of "this past year"
        {
            ToTheNextSeason(loop);
        }

        Assert.Equal(stamp, hills.OverSince[(int)Goods.Firewood]); // still over (330 − 8 × 10), the stamp held
        Assert.Contains("still holds 250 of your firewood, from these 2 years", world.SayTheOffer(Hills, Goods.Firewood)!, StringComparison.Ordinal);

        // Hashed: the stamp is a fact the count cannot give back.
        ulong hash = StateHash.Compute(world);
        hills.OverSince[(int)Goods.Firewood]++;
        Assert.NotEqual(hash, StateHash.Compute(world));
        hills.OverSince[(int)Goods.Firewood]--;
        Assert.Equal(hash, StateHash.Compute(world));

        // Saved and loaded.
        JsonObject now = SaveGame.Capture(loop, "test", "now", "code");
        SimWorld back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(now))!.AsObject(), world.Config, new InMemoryLogSink()).World;
        Assert.Equal(stamp, back.NeighbourStocks[Hills].OverSince[(int)Goods.Firewood]);
        Assert.Equal(hash, StateHash.Compute(back));

        // A save from before towns remembered reads every want as within its size.
        JsonObject document = SaveGame.Capture(loop, "test", "then", "code");
        foreach (JsonNode? n in document["world"]!["neighbours"]!.AsArray())
        {
            Assert.True(n!.AsObject().Remove("over_since"));
        }

        SimWorld old = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config, new InMemoryLogSink()).World;
        Assert.Equal(0, old.NeighbourStocks[Hills].OverSince[(int)Goods.Firewood]);
        Assert.Equal(250, old.NeighbourStocks[Hills].Held[(int)Goods.Firewood]);

        // Back within its size, the stamp clears.
        hills.Held[(int)Goods.Firewood] = 205;
        ToTheNextSeason(loop);
        Assert.Equal(0, hills.OverSince[(int)Goods.Firewood]);
    }
}

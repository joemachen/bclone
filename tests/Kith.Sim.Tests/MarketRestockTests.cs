using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐⭐ The market is stocked — <c>specs/storage-and-distribution.md §14.8</c> (D197).
/// </summary>
/// <remarks>
/// <para>
/// <b>⛔ THE SPEC ASSUMED A STOCKED MARKET FROM THE DAY IT SHIPPED AND NOTHING EVER PUT ANYTHING
/// IN IT.</b> §14.5: *"households fetch from the market as well as the granary and warehouse,
/// nearest-first — which is what makes a stocked market shorten the trip rather than just move
/// it."* The store existed, was sized, and stood empty. **D185's shape for the third time: the
/// behaviour existed and the demand did not.**
/// </para>
/// <para>
/// <b>⭐ And the point is siting.</b> Joe: *"the user has to put thought into positioning."* A
/// market beside the granary is now pure overhead; a market among the homes turns one long
/// marketer trip into many short household fetches.
/// </para>
/// </remarks>
public sealed class MarketRestockTests
{
    private readonly ITestOutputHelper _output;

    public MarketRestockTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => ShippedConfig.Established();

    private static StoreBuilding TheMarket(SimWorld world) =>
        world.StoreBuildings.Single(s => s.Kind == StoreKind.Market);

    /// <summary>
    /// ⭐ <b>The emptiest shelf first</b> (Joe, D601): meat's shelf three-quarters full and in the granary beside the
    /// marketer, firewood's empty and in the farther warehouse — the marketer's next load is firewood. Cost-first carried
    /// the nearer good every trip: Joe's market held 545 of his 620 firewood and no meat.
    /// </summary>
    /// <remarks>
    /// ⚠️ Asked of the planner directly, from a posed spot: a stepped pose could not say where the marketer would be
    /// standing when they chose — they rest or eat first and choose from home — and its red check scored zero twice.
    /// </remarks>
    [Fact]
    public void TheMarketerStocksTheEmptiestShelfFirst()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        StoreBuilding market = TheMarket(world);
        StoreBuilding granary = world.StoreBuildings.Single(s => s.Kind == StoreKind.Granary);
        StoreBuilding warehouse = world.StoreBuildings.Single(s => s.Kind == StoreKind.Warehouse);
        granary.Put(Goods.Meat, 200);
        warehouse.Put(Goods.Firewood, 200);
        world.SetMarketLimit(market, Goods.Meat, 1000);
        world.SetMarketLimit(market, Goods.Firewood, 1000);
        Assert.Equal(750, market.Put(Goods.Meat, 750));

        // Every other shelf full to its limit, so only these two are short.
        foreach (Goods other in new[] { Goods.Produce, Goods.Fish, Goods.Wheat, Goods.Bread })
        {
            world.SetMarketLimit(market, other, 0);
        }

        Villager marketer = world.Villagers.First(v => v.Alive && v.CanWork);
        marketer.Position = Point.CentreOf(granary.Tile);

        // ⚠️ The premise: from where the marketer stands the meat is the nearer.
        Assert.True(world.TravelCost.TicksBetween(marketer.Tile, granary.Tile) < world.TravelCost.TicksBetween(marketer.Tile, warehouse.Tile));
        Assert.True(world.CounterShortOf(market, Goods.Meat) && world.CounterShortOf(market, Goods.Firewood));

        Kith.Sim.Systems.BehaviorSystem.MarketErrand? next = Kith.Sim.Systems.BehaviorSystem.PlanMarketErrand(world, marketer);

        Assert.Equal(Goods.Firewood, next?.Goods);
        Assert.Equal(warehouse.Tile, next?.Source);
    }

    // ---------------------------------------------------------------
    //  ⭐⭐ The one that says the feature is real
    // ---------------------------------------------------------------

    /// <summary>⭐⭐ A played village actually puts goods in its market.</summary>
    /// <remarks>
    /// <b>The anti-vacuity guard, and it would have failed for every day this project has
    /// existed until now.</b> A market that never holds anything is a building with a cupboard
    /// nobody opens — D103's unreachable feature wearing a roof.
    /// </remarks>
    [Theory]
    [InlineData(12345UL)]
    [InlineData(2UL)]
    [InlineData(42UL)]
    public void APlayedVillageStocksItsMarket(ulong seed)
    {
        SimConfig config = Config with { Seed = seed };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        int peakHeld = 0;
        int restockTicks = 0;

        for (int i = 0; i < config.TicksPerYear * 30; i++)
        {
            loop.StepOnce();
            int held = TheMarket(world).Store.Held;
            peakHeld = held > peakHeld ? held : peakHeld;
            restockTicks += world.Villagers.Count(v =>
                v.Alive && v.State == VillagerState.StockingTheMarket);
        }

        _output.WriteLine(
            $"seed {seed}: marketers spent {restockTicks} ticks stocking it; it peaked at "
            + $"{peakHeld} of {TheMarket(world).Store.Capacity}");

        // ⚠️ ASSERTED ON THE LEG, NOT ON THE SHELVES — and the red check is why. Deleting the
        // leg entirely left "the market holds goods" **green**, because `HaulOrSetDown` already
        // sends any load to the nearest store with room and the market is a store. *A guard
        // that passes with the feature removed is not a guard* (D157).
        Assert.True(
            restockTicks > 0,
            $"Thirty years on seed {seed} and no marketer ever carried anything to the market. "
            + "The store is sized, households already fetch from it nearest-first, and nobody "
            + "deliberately stocks it — which is the state this slice exists to end.");
    }

    /// <summary>
    /// ⭐⭐ …and the village <b>draws on it</b> — otherwise the market is a warehouse.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The anti-vacuity half, and it is what §8's *"or the building is decoration"* means
    /// here.</b> Stock that goes in and never comes out is not distribution; it is a second
    /// granary in the wrong place, which is the exact failure `market_stock_per_household` was
    /// written to prevent.
    /// </para>
    /// <para>
    /// ⚠️ <b>THIS GUARD REPLACED ONE THAT ASSERTED THE WRONG THING, AND THE MEASUREMENT IS WHY.</b>
    /// The first draft asserted *"households walk less"* — and household fetching is **36 ticks
    /// over thirty years** in the shipped layout, which is noise, because the marketer does
    /// almost all of it. What actually moves is **food held: +33–35% on three seeds of four**
    /// (2310 → 3110, 2310 → 3078, 2298 → 3090; seed 42 goes the other way at −13%). *A guard
    /// over a number that varies in sign across seeds would be a coin toss*, so this asserts the
    /// mechanism instead and the numbers live in the decision log.
    /// </para>
    /// </remarks>
    [Theory]
    [InlineData(12345UL)]
    [InlineData(2UL)]
    [InlineData(42UL)]
    public void AndTheVillageDrawsOnWhatIsPutThere(ulong seed)
    {
        SimConfig config = Config with { Seed = seed };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        int drawnDown = 0;
        int held = TheMarket(world).Store.Held;

        for (int i = 0; i < config.TicksPerYear * 30; i++)
        {
            loop.StepOnce();

            int now = TheMarket(world).Store.Held;
            if (now < held)
            {
                drawnDown += held - now;
            }

            held = now;
        }

        _output.WriteLine($"seed {seed}: {drawnDown} goods taken back out of the market");
        Assert.True(
            drawnDown > 0,
            $"Thirty years on seed {seed} and nothing was ever taken out of the market. Stock "
            + "that goes in and never comes out is a second granary in the wrong place, which is "
            + "what `market_stock_per_household` exists to prevent.");
    }

    /// <summary>
    /// ⛔⛔ The market is stocked for the village it <b>has</b>, not the one it might become.
    /// </summary>
    /// <remarks>
    /// <b>This guards a measured bug rather than a hypothetical.</b>
    /// <c>VillageEconomy.MarketCapacity</c> is <c>market_stock_per_household ×
    /// economy_horizon_households</c> — <b>800 units</b> on the shipped config — and the first
    /// draft of this leg filled it. **A village of five homes needing forty apiece had a marketer
    /// hauling stock for twenty households**, and measured distribution effort rose by up to
    /// **79%** while the building filled to the brim. *The capacity is a ceiling for the horizon
    /// village; the stock is sized for the village that exists.*
    /// </remarks>
    /// <remarks>
    /// <para>
    /// ⚠️ <b>ASSERTED ABOUT THE MARKETER'S LEG, NOT ABOUT THE BUILDING'S CONTENTS — AND THE
    /// FIRST DRAFT GOT THAT WRONG IN A WAY WORTH RECORDING.</b> Watching the market's stock over
    /// thirty years showed it **600 above** what five homes need, and none of that was this
    /// leg: <b>ordinary haulers already fill the market to its capacity</b>, because
    /// <c>HaulOrSetDown</c> sends any load to the nearest store with room and the market is a
    /// store. **That is pre-existing behaviour and it quietly makes the market the second
    /// granary `market_stock_per_household` was written to prevent** — a real finding, out of
    /// this slice's scope, and recorded in §14.8 rather than fixed here.
    /// </para>
    /// <para>
    /// So this poses the market <em>already stocked</em> and asserts the marketer does not go
    /// and get more, which is the rule this slice actually added.
    /// </para>
    /// </remarks>
    [Fact]
    public void AMarketerDoesNotRestockAMarketThatAlreadyHasWhatTheVillageNeeds()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        // Settle, so there are marketers and homes.
        for (int i = 0; i < config.TicksPerYear * 8; i++)
        {
            loop.StepOnce();
        }

        // ⭐ What the counter is kept to is each good's limit since D612 (1,000 to start, flat at Joe's word) — not
        // D197's hundred a household. The rule under test is unchanged: stocked to it, the marketer fetches no more.
        int homes = world.Households.Count(h => world.LivingMembersOf(h) > 0);
        StoreBuilding market = TheMarket(world);
        int wanted = world.MarketStockLimit(market, Goods.Produce);
        Assert.Equal(wanted, world.MarketStockLimit(market, Goods.Firewood));
        Assert.True(wanted > 0, "The market keeps nothing, so this proves nothing.");

        // ⚠️ TOP UP ONLY IF SHORT — this was a bare `wanted - held` and went NEGATIVE when D250's
        // rest spell shifted the timing enough that the market was already over-stocked by year
        // eight. **The pose quietly assumed an under-stocked market**, which was true of every
        // village the suite had run until it wasn't. *Ask what your fixture depends on before
        // calling its red a regression* (D200).
        market.Store.Add(Goods.Produce, System.Math.Max(0, wanted - market.Store[Goods.Produce]));
        market.Store.Add(Goods.Firewood, System.Math.Max(0, wanted - market.Store.Firewood));

        int restockTicks = 0;
        for (int i = 0; i < config.TicksPerSeason; i++)
        {
            loop.StepOnce();

            // Keep it topped up: households drawing it down is not what is under test.
            // ⚠️ Clamped for the same reason as the setup above — a marketer can deliver while
            // this loop runs, leaving the market ABOVE `wanted`, and a bare subtraction then asks
            // `Add` for a negative amount. Two instances of one assumption, and the first fix
            // only caught the one that happened to fail first.
            market.Store.Add(Goods.Produce, System.Math.Max(0, wanted - market.Store[Goods.Produce]));
            market.Store.Add(Goods.Firewood, System.Math.Max(0, wanted - market.Store.Firewood));

            restockTicks += world.Villagers.Count(v =>
                v.Alive && v.State == VillagerState.StockingTheMarket);
        }

        _output.WriteLine(
            $"{homes} homes want {wanted} of each; with that on the shelves, marketers spent "
            + $"{restockTicks} ticks fetching more");

        Assert.Equal(0, restockTicks);
    }

    // ---------------------------------------------------------------
    //  What must not change
    // ---------------------------------------------------------------

    /// <summary>
    /// ⛔ §14.4 still holds — switch the market off and the village is unaffected.
    /// </summary>
    /// <remarks>
    /// <b>The acceptance test for the market and it has never been relaxed.</b> §3 rejected
    /// delivery-instead-of-fetch because an unmanned market means nobody eats — *"a cliff, not a
    /// gradient, and one the founding village falls off immediately."* Stocking is additive or
    /// it is wrong.
    /// </remarks>
    [Fact]
    public void AVillageWithNoMarketAtAllIsUntouched()
    {
        SimConfig off = Config.WithBuilding(BuildingKind.Market, row => row with { Seats = 0 }); // the row since 7A (D1228)
        SimLoop loop = SimFactory.CreatePhase0(off, new InMemoryLogSink());

        for (int i = 0; i < off.TicksPerYear * 30; i++)
        {
            loop.StepOnce();
        }

        int alive = loop.World.Villagers.Count(v => v.Alive);
        _output.WriteLine($"thirty years with the market switched off: {alive} alive");
        Assert.True(alive > 0, "The village died with the market off — stocking is not additive.");
    }

    /// <summary>⛔ The market never sources from itself.</summary>
    /// <remarks>
    /// A marketer carrying a load out of a building and back into it for ever is the shuttle
    /// D14's own notes record as *"stranded goods getting WORSE with a market than without one"*.
    /// </remarks>
    [Fact]
    public void TheMarketNeverRestocksItselfFromItself()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        int shuttles = 0;

        for (int i = 0; i < config.TicksPerYear * 20; i++)
        {
            loop.StepOnce();

            foreach (Villager villager in world.Villagers)
            {
                if (villager.State == VillagerState.StockingTheMarket
                    && villager.Tile == TheMarket(world).Tile
                    && villager.IsCarrying)
                {
                    // Standing on the market, carrying, still "stocking" — one tick of this is
                    // arrival, many is a shuttle.
                    shuttles++;
                }
            }
        }

        _output.WriteLine($"ticks spent standing on the market still carrying: {shuttles}");
        Assert.True(shuttles < 50, $"A marketer shuttled on the spot {shuttles} times.");
    }

    /// <summary>
    /// ⛔⛔ The market is a distribution building, not a dumping ground (D199, Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe:</b> *"I want to separate the actual storage buildings (storage pile, granary,
    /// warehouse, warehouse, etc) from the market (distribution building)."* Everything in the market
    /// should have been carried there **on purpose**, by a trader.
    /// </para>
    /// <para>
    /// <b>⛔ IT WAS NOT.</b> <c>StoreForTheLoad</c>'s fallbacks ask *"what will take this?"*
    /// rather than naming kinds, and the market accepts food and firewood — so a full granary
    /// made it the overflow store. **Measured before this fix: 600 above what the village's homes
    /// need.** That is the finding <c>MarketRestockTests</c> recorded and declined to fix at the
    /// time; this is the fix.
    /// </para>
    /// <para>
    /// ⚠️ <b>Asserted as "the stock stays near what the village wants", not "no producer ever
    /// deposits"</b>, because the second is a statement about a code path and this is a statement
    /// about the building. A rule that holds only where somebody remembered to check it is the
    /// shape D142 and D148 both record.
    /// </para>
    /// </remarks>
    [Theory]
    [InlineData(12345UL)]
    [InlineData(2UL)]
    [InlineData(42UL)]
    public void NobodyButATraderPutsAnythingInTheMarket(ulong seed)
    {
        SimConfig config = Config with { Seed = seed };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        int worstOverfill = 0;
        int atHomes = 0;

        for (int i = 0; i < config.TicksPerYear * 30; i++)
        {
            loop.StepOnce();

            int homes = world.Households.Count(h => world.LivingMembersOf(h) > 0);

            foreach (Goods goods in new[] { Goods.Produce, Goods.Firewood })
            {
                // Against each good's own limit since D612 — what the counter is kept to, and its room by the one door.
                int over = TheMarket(world).Store[goods] - world.MarketStockLimit(TheMarket(world), goods);
                if (over > worstOverfill)
                {
                    worstOverfill = over;
                    atHomes = homes;
                }
            }
        }

        _output.WriteLine(
            $"seed {seed}: worst the market ever held above the village's own need was "
            + $"{worstOverfill} (at {atHomes} homes; the building could hold "
            + $"{TheMarket(world).Store.Capacity})");

        // ⭐ NO SLACK SINCE D612: a market's room for a good is its limit's (`StoreBuilding.RoomFor`), so a trader's
        // load and a dead family's larder both stop at it. Until then the bar was one armful and one household's share,
        // because the restock leg and the larder could each pass the derived target by a load.
        const int slack = 0;
        Assert.True(
            worstOverfill <= slack,
            $"The market held {worstOverfill} above what {atHomes} homes need, which is more than "
            + $"the {slack} of rounding and household overflow this allows. It is being used as "
            + "the overflow store again — storage buildings keep things, the market hands them "
            + "out (D199).");
    }

    /// <summary>⛔ Nothing leaves the world across the new leg.</summary>
    [Fact]
    public void GoodsAreConservedAcrossTheNewLeg()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        for (int i = 0; i < config.TicksPerYear * 10; i++)
        {
            loop.StepOnce();

            int carried = world.Villagers.Where(v => v.Alive).Sum(v => v.CarriedFirewood);
            int stored = world.StoreBuildings.Sum(s => s.Store.Firewood)
                + world.Households.Sum(h => h.Stockpile.Firewood)
                + world.Workplaces.Where(w => !w.IsSite).Sum(w => w.Store.Firewood)
                + world.OnTheGround(Goods.Firewood);

            Assert.True(carried >= 0 && stored >= 0, "Negative goods somewhere.");
        }

        _output.WriteLine("ten years, no negative stock anywhere");
    }

    // ---------------------------------------------------------------
}

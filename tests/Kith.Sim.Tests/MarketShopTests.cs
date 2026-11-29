using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// The market is a shop — <c>specs/storage-and-distribution.md §14.9</c> (D372, Joe).
/// </summary>
/// <remarks>
/// <para>
/// Joe, three times over: *"villagers should be going to the market and the marketer replenishes
/// their market from the granary. the villagers should only go to the granary if there is no
/// market nearby or the market doesnt have any food"*; *"deliveries go"*; *"it should be when
/// larder items get to 50% of their total maximum, not as soon as it is below 99%"*; and a limit
/// per good per market that the player sets.
/// </para>
/// <para>
/// Four rules, each with its own guard here: a household shops at a market before a storehouse;
/// a household goes at half a larder and comes back to target; a market is stocked to its own
/// limit and never past it; and the marketer's day starts with the counter. The 300-year
/// market-off run in <see cref="MarketTests"/> is still the acceptance test.
/// </para>
/// </remarks>
public sealed class MarketShopTests
{
    private readonly ITestOutputHelper _output;

    public MarketShopTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static SimLoop Build(SimConfig config) =>
        SimFactory.CreatePhase0(config, new InMemoryLogSink());

    // ---------------------------------------------------------------
    //  ⭐⭐ The market comes first (Joe)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ A stocked market wins the household's errand over a stocked granary that is
    /// <b>nearer</b> — and an empty market loses it back to the granary.
    /// </summary>
    /// <remarks>
    /// Nearest-of-any-store was §14.5's rule since D14 and it is exactly what Joe saw as
    /// *"bum rushing the granary"*: the granary stands beside the homes, so the market — a few
    /// tiles further — never won a single trip. The rule now is a market that holds the good,
    /// then storage only if no market is reachable or none holds it. Since D671 the market wins
    /// only within <c>market_detour_ticks</c> of the storehouse's walk; this pose is nine ticks
    /// apart, so the margin is held wide here and <see cref="AHouseholdWalksPastAFarMarketToTheGranary"/>
    /// guards the margin itself.
    /// </remarks>
    [Fact]
    public void AHouseholdFetchesFromTheMarketBeforeTheGranary()
    {
        // The market moved a few tiles out, so that "nearest" and "market" disagree.
        SimConfig config = Config with { MarketX = 6, MarketY = 5, MarketDetourTicks = 20 };
        SimWorld world = Build(config).World;

        Villager villager = world.Villagers.First(v => v.Alive && v.CanWork);
        Household home = world.HouseholdOf(villager);
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        StoreBuilding market = world.AnyStoreOf(StoreKind.Market);

        int toGranary = world.TravelCost.TicksBetween(villager.Tile, granary.Tile);
        int toMarket = world.TravelCost.TicksBetween(villager.Tile, market.Tile);
        Assert.True(toMarket != TravelCostField.Unreachable, "the posed market is across water");
        Assert.True(toMarket > toGranary,
            $"the market ({toMarket} ticks) is not further than the granary ({toGranary}), so nearest-first would pass this for free");

        granary.Store.Receive(Goods.Produce, 400);
        market.Store.Receive(Goods.Produce, 120);
        home.Stockpile.TryTake(Goods.Produce, home.Stockpile[Goods.Produce]);
        Assert.Equal(0, world.FoodIn(home.Stockpile));

        StoreBuilding? first = BehaviorSystem.PlanFetchForTest(world, villager);
        _output.WriteLine(
            $"{home.Name}'s larder is empty; the granary is {toGranary} ticks away, the market {toMarket}: "
            + $"they go to {first?.Name ?? "nowhere"}");
        Assert.Same(market, first);

        market.Store.TryTake(Goods.Produce, market.Store[Goods.Produce]);
        StoreBuilding? second = BehaviorSystem.PlanFetchForTest(world, villager);
        _output.WriteLine($"with the market empty they go to {second?.Name ?? "nowhere"}");
        Assert.Same(granary, second);

        // ⛔ A SCRAP AT THE COUNTER IS NOT A STOCKED COUNTER: five food at the market and four
        // hundred in the granary is a trip to the granary — written as "any at all", the three
        // fish the last fetch left behind captured every trip, and a village on the edge starved
        // beside a granary. But a scrap is still the last resort when nothing else holds any.
        market.Store.Receive(Goods.Produce, 5);
        StoreBuilding? third = BehaviorSystem.PlanFetchForTest(world, villager);
        _output.WriteLine($"with five at the market and 400 in the granary they go to {third?.Name ?? "nowhere"}");
        Assert.Same(granary, third);

        granary.Store.TryTake(Goods.Produce, granary.Store[Goods.Produce]);
        StoreBuilding? last = BehaviorSystem.PlanFetchForTest(world, villager);
        _output.WriteLine($"with five at the market and nothing in the granary they go to {last?.Name ?? "nowhere"}");
        Assert.Same(market, last);
    }

    /// <summary>
    /// ⭐ <i>Nearby</i> has a number (D670–D671): a stocked granary <b>more than
    /// <c>market_detour_ticks</c> nearer</b> than the stocked market takes the trip; one exactly at
    /// the margin does not; an empty granary never does.
    /// </summary>
    /// <remarks>
    /// Joe's D372 sentence was *"only go to the granary if there is no market nearby"*, and
    /// *nearby* was built as *reachable*. D668 measured a fifth of every adult's ticks as the
    /// shopping; D670's sweep of his villages found a market beside the granary 3–4 ticks further
    /// for most homes (that market must keep winning) and a second granary out among the homes
    /// 5–17 ticks nearer for a few (`specs/logistics.md §5.6`). The shipped margin is 4; this pose
    /// is nine apart, so at the shipped margin the granary wins, at a margin of nine the market
    /// does, and at eight the granary again — the edge pinned from both sides.
    /// </remarks>
    [Fact]
    public void AHouseholdWalksPastAFarMarketToTheGranary()
    {
        SimConfig posed = Config with { MarketX = 6, MarketY = 5 };
        (SimWorld world, Villager villager, StoreBuilding granary, StoreBuilding market) = Pose(posed);
        int toGranary = world.TravelCost.TicksBetween(villager.Tile, granary.Tile);
        int toMarket = world.TravelCost.TicksBetween(villager.Tile, market.Tile);
        int gap = toMarket - toGranary;
        Assert.True(gap > posed.MarketDetourTicks,
            $"the pose must put the market more than the shipped margin ({posed.MarketDetourTicks}) beyond the granary; it is {gap} ticks further");

        StoreBuilding? shipped = BehaviorSystem.PlanFetchForTest(world, villager);
        _output.WriteLine($"granary {toGranary} ticks, market {toMarket}, margin {posed.MarketDetourTicks}: they go to {shipped?.Name ?? "nowhere"}");
        Assert.Same(granary, shipped);

        granary.Store.TryTake(Goods.Produce, granary.Store[Goods.Produce]);
        StoreBuilding? granaryEmpty = BehaviorSystem.PlanFetchForTest(world, villager);
        _output.WriteLine($"with the granary empty they go to {granaryEmpty?.Name ?? "nowhere"}");
        Assert.Same(market, granaryEmpty);

        // ⛔ A SCRAP IN THE NEARER GRANARY IS NOT A STOCKED GRANARY: the margin applies only to a storehouse
        // holding the trip's worth. Written as "any at all" it sent every trip to a granary holding three fish
        // past a full market, and the five-valley ledger lost two people to it.
        granary.Store.Receive(Goods.Produce, 5);
        StoreBuilding? scrap = BehaviorSystem.PlanFetchForTest(world, villager);
        _output.WriteLine($"with five in the near granary and 120 at the market they go to {scrap?.Name ?? "nowhere"}");
        Assert.Same(market, scrap);
        granary.Store.Receive(Goods.Produce, 395);

        // The edge, from both sides: a margin equal to the gap keeps the market ("more than"), one less loses it.
        (SimWorld atTheEdge, Villager v1, _, StoreBuilding m1) = Pose(posed with { MarketDetourTicks = gap });
        StoreBuilding? edge = BehaviorSystem.PlanFetchForTest(atTheEdge, v1);
        _output.WriteLine($"margin {gap}: they go to {edge?.Name ?? "nowhere"}");
        Assert.Same(m1, edge);

        (SimWorld justInside, Villager v2, StoreBuilding g2, _) = Pose(posed with { MarketDetourTicks = gap - 1 });
        StoreBuilding? inside = BehaviorSystem.PlanFetchForTest(justInside, v2);
        _output.WriteLine($"margin {gap - 1}: they go to {inside?.Name ?? "nowhere"}");
        Assert.Same(g2, inside);

        static (SimWorld, Villager, StoreBuilding, StoreBuilding) Pose(SimConfig config)
        {
            SimWorld world = Build(config).World;
            Villager villager = world.Villagers.First(v => v.Alive && v.CanWork);
            Household home = world.HouseholdOf(villager);
            StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
            StoreBuilding market = world.AnyStoreOf(StoreKind.Market);
            granary.Store.Receive(Goods.Produce, 400);
            market.Store.Receive(Goods.Produce, 120);
            home.Stockpile.TryTake(Goods.Produce, home.Stockpile[Goods.Produce]);
            return (world, villager, granary, market);
        }
    }

    // ---------------------------------------------------------------
    //  ⭐ Half a larder, then back to target (Joe)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A larder at 60 % of target sends nobody; at 50 % somebody goes — and keeps going
    /// until the larder is back at target, not one armful over the line.
    /// </summary>
    /// <remarks>
    /// The second half is the one that costs state: a household of two wants 190 food and an
    /// armful is 40, so a trigger alone would leave every larder hovering between a half and
    /// three-quarters. <c>Household.ToppingUpFood</c> is set when the trigger fires and cleared
    /// at target, so the trips come back to back — Joe's *"fewer, fuller trips"*.
    /// </remarks>
    [Fact]
    public void AHouseholdFetchesAtHalfALarder()
    {
        // ⚠️ AT AN ARMFUL OF 40, ON PURPOSE (D537). The claim is the run of trips — `ToppingUpFood` set at
        // the trigger, cleared at target — and it cannot be seen unless the larder wants more than two
        // armfuls. At the shipped 80 a couple's 150 fits in two, which is what the armful was doubled
        // for (`armful-and-meals.md`); the rule itself never reads the armful's size.
        // ⚠️ RED-CHECKED (D537): a household that never remembers the top-up (`StillShort(..., false)`) scores
        // ZERO here, on the parent commit as on this one: over a season the larder falls back under the trigger and
        // fires again, so the trips add up anyway. `ALoadOnItsWayHomeCountsAsHeld` is the guard that reddens.
        SimConfig config = Config with { CarryCapacity = 40 };
        SimLoop loop = Build(config);
        SimWorld world = loop.World;

        Villager villager = world.Villagers.First(v => v.Alive && v.CanWork);
        Household home = world.HouseholdOf(villager);
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        granary.Store.Receive(Goods.Produce, 1000);

        int target = world.TargetFoodFor(home);
        Assert.True(target > config.CarryCapacity * 2,
            $"a target of {target} fits in two armfuls, so this could not tell one trip from a run of them");

        SetLarder(home, target * 60 / 100);
        Assert.Null(BehaviorSystem.PlanFetchForTest(world, villager));

        SetLarder(home, target * 50 / 100);
        Assert.NotNull(BehaviorSystem.PlanFetchForTest(world, villager));

        // And the run of trips: the larder comes back to target within a season — with nobody
        // gathering, so what the larder gains it gains by fetching (a forager's own take would
        // carry it past target and pass this for free; measured, the flag scored zero without this).
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, 0);
        }

        // ⚠️ WHAT THE TRIPS BROUGHT, NOT THE LARDER'S PEAK (D529). The household eats out of this larder while
        // it is being filled, and since the founders' meals were spread over the meal's cycle
        // (`skills-catalog.md §3.5a`) a meal lands between two deliveries: the peak read 137 of a 139 bar
        // with every trip made. With nobody gathering, every rise in the larder is a fetch, so the claim —
        // trips come back to back until the larder is at target — is the start plus what they delivered.
        int fullest = 0;
        int delivered = 0;
        int was = world.FoodIn(home.Stockpile);
        int start = was;
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            int now = world.FoodIn(home.Stockpile);
            delivered += System.Math.Max(0, now - was);
            was = now;
            fullest = System.Math.Max(fullest, now);
        }

        _output.WriteLine(
            $"{home.Name} wants {target}; from {start} the trips brought {delivered} within a season and the larder "
            + $"reached {fullest} (one armful would have stopped at {target / 2 + config.CarryCapacity})");
        Assert.True(start + delivered > target / 2 + config.CarryCapacity,
            $"the trips brought {delivered} — one armful over the trigger, not back to target");
        Assert.True(start + delivered >= target * 9 / 10, $"the trips never brought the larder back near {target} ({start} + {delivered})");
    }

    /// <summary>The anti-vacuity half of the trigger: the same dial, read from config.</summary>
    [Fact]
    public void TheTriggerIsTheDialAndNotAConstant()
    {
        SimConfig config = Config with { FetchBelowSharePercent = 80 };
        SimWorld world = Build(config).World;

        Villager villager = world.Villagers.First(v => v.Alive && v.CanWork);
        Household home = world.HouseholdOf(villager);
        world.AnyStoreOf(StoreKind.Granary).Store.Receive(Goods.Produce, 1000);

        // Above the dial first — once the trigger has fired the top-up keeps going, by design.
        int target = world.TargetFoodFor(home);
        SetLarder(home, target * 85 / 100);
        Assert.Null(BehaviorSystem.PlanFetchForTest(world, villager));

        SetLarder(home, target * 75 / 100);
        Assert.NotNull(BehaviorSystem.PlanFetchForTest(world, villager));
    }

    // ---------------------------------------------------------------
    //  ⭐ The market's own limit (Joe)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A market limited to 200 firewood beside a warehouse of 1,000 holds about 200; raise
    /// the limit and it climbs; set it to 0 and the marketer stops stocking it and never empties it.
    /// </summary>
    /// <remarks>
    /// A limit is a ceiling, not an order to clear — D62's shape for the village limits, one
    /// building down. Posed in spring, when no household fetches firewood, so what the counter
    /// holds is the marketer's doing and nobody else's.
    /// </remarks>
    [Fact]
    public void AMarketIsStockedToItsOwnLimit()
    {
        // Fever off (D955): an unattended village must live long enough for this.
        SimConfig config = ShippedConfig.EstablishedWithNoFever();
        SimLoop loop = Build(config);
        SimWorld world = loop.World;

        // Settle, so there are marketers and homes; then to the next spring.
        loop.Step(config.TicksPerYear * 8);
        while (world.Clock.Season != Season.Spring)
        {
            loop.StepOnce();
        }

        StoreBuilding market = world.StoreBuildings.Single(s => s.Kind == StoreKind.Market);
        StoreBuilding warehouse = world.AnyStoreOf(StoreKind.Warehouse);
        Assert.True(world.Workplaces.Any(w => w.Kind == JobKind.Marketer && w.Places > 0), "no market to work");

        market.Store.TryTake(Goods.Firewood, market.Store.Firewood);
        warehouse.Store.Receive(Goods.Firewood, 1000 - warehouse.Store.Firewood);

        // ⚠️ AND THE MARKETER'S SEASON IS FIREWOOD'S ALONE (D448's first small fix moved it).
        // The guard read a season's restocking as the firewood limit's, which held only while the
        // stores happened to hold no food: once forester hands stopped idling on saplings, this
        // village banked food, the one marketer spent half the spring topping up produce
        // (7 → 193), and the firewood stopped at 148. The counter's other goods are held at 0 for
        // the run, so how much food the village has banked cannot decide a firewood guard.
        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            var other = (Goods)g;
            if (other != Goods.Firewood && market.CanEverHold(other))
            {
                Assert.True(world.SetMarketLimit(market, other, 0).Allowed);
            }
        }

        Assert.True(world.SetMarketLimit(market, Goods.Firewood, 200).Allowed);
        int most = RunASeason();
        _output.WriteLine($"limited to 200: the counter peaked at {most} firewood, ends at {market.Store.Firewood}");
        Assert.True(most <= 200, $"the market was stocked past its limit ({most})");
        Assert.True(market.Store.Firewood >= 200 - config.CarryCapacity, $"the market was never stocked up to its limit ({market.Store.Firewood})");

        Assert.True(world.SetMarketLimit(market, Goods.Firewood, 400).Allowed);
        most = RunASeason();
        _output.WriteLine($"raised to 400: the counter peaked at {most}");
        Assert.True(most > 200, "raising the limit did not let the marketer stock more");
        Assert.True(most <= 400, $"the market was stocked past its raised limit ({most})");

        int held = market.Store.Firewood;
        Assert.True(world.SetMarketLimit(market, Goods.Firewood, 0).Allowed);
        most = RunASeason();
        _output.WriteLine($"limited to 0: the counter held {held}, peaked at {most}, ends at {market.Store.Firewood}");
        Assert.True(most <= held, "a limit of 0 did not stop the marketer stocking firewood");
        Assert.True(market.Store.Firewood > 0, "a limit of 0 emptied the counter — a limit is a ceiling, not an order to clear");

        int RunASeason()
        {
            int peak = 0;
            for (int tick = 0; tick < config.TicksPerSeason; tick++)
            {
                loop.StepOnce();
                warehouse.Store.Receive(Goods.Firewood, System.Math.Max(0, 1000 - warehouse.Store.Firewood));
                peak = System.Math.Max(peak, market.Store.Firewood);
            }

            return peak;
        }
    }

    /// <summary>
    /// ⭐ The limits may not add up past the room (D612, Joe: <i>"the market panel should limit the user from setting a total
    /// limit for all items beyond the building's max capacity … add a limit enforcement"</i>): up to what the other goods
    /// leave is accepted, a unit past it is refused in words and changes nothing; clearing goes back to the starting limit.
    /// A good the market never holds, and a store that is not a market, are refused as before.
    /// </summary>
    [Fact]
    public void ALimitIsBoundedByWhatTheOtherGoodsLeave()
    {
        SimWorld world = Build(Config).World;
        StoreBuilding market = world.AnyStoreOf(StoreKind.Market);
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);

        int most = market.MostItMayKeep(Goods.Firewood);
        Assert.Equal(market.Store.Capacity - (market.KeptInAll - market.KeepsUpTo(Goods.Firewood)), most);
        Assert.True(world.SetMarketLimit(market, Goods.Firewood, most).Allowed);
        Assert.Equal(most, world.MarketStockLimit(market, Goods.Firewood));
        Assert.Equal(market.Store.Capacity, market.KeptInAll);

        PlacementVerdict past = world.SetMarketLimit(market, Goods.Firewood, most + 1);
        _output.WriteLine(past.Reason);
        Assert.False(past.Allowed);
        Assert.Contains("at most", past.Reason, StringComparison.Ordinal);
        Assert.Equal(most, world.MarketStockLimit(market, Goods.Firewood));

        // Every other good is full up now: not one more unit of forage.
        Assert.False(world.SetMarketLimit(market, Goods.Produce, world.MarketStockLimit(market, Goods.Produce) + 1).Allowed);
        Assert.True(world.SetMarketLimit(market, Goods.Produce, 10).Allowed);

        Assert.False(world.SetMarketLimit(market, Goods.Logs, 10).Allowed);
        Assert.False(world.SetMarketLimit(granary, Goods.Produce, 10).Allowed);
        Assert.True(world.SetMarketLimit(market, Goods.Firewood, null).Allowed);
        Assert.Null(market.Limits.For(Goods.Firewood));
        Assert.Equal(Config.MarketStartingLimit, world.MarketStockLimit(market, Goods.Firewood));
    }

    /// <summary>A market's limits and a household's topping-up are state, so the hash reads them (D7's anti-vacuity).</summary>
    [Fact]
    public void TheHashCoversALimitAndAToppingUp()
    {
        SimWorld world = Build(Config).World;
        StoreBuilding market = world.AnyStoreOf(StoreKind.Market);

        ulong before = StateHash.Compute(world);
        Assert.True(world.SetMarketLimit(market, Goods.Produce, 0).Allowed);
        ulong limited = StateHash.Compute(world);
        Assert.NotEqual(before, limited);

        // ⛔ Null and zero diverge, as they do for the village's limits (D51).
        Assert.True(world.SetMarketLimit(market, Goods.Produce, null).Allowed);
        Assert.Equal(before, StateHash.Compute(world));

        world.Households[0].ToppingUpFood = !world.Households[0].ToppingUpFood;
        Assert.NotEqual(before, StateHash.Compute(world));
    }

    // ---------------------------------------------------------------
    //  ⭐ The marketer's day: the counter first
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ With a bare counter AND a farm buffer to clear, the marketer stocks the counter first.
    /// </summary>
    /// <remarks>
    /// The restock leg was offered LAST since D197 (*"once houses are full"*), behind the
    /// deliveries that no longer exist. The counter is the shop now, so it is the first thing a
    /// marketer sees to; a buffer is cleared with nothing more pressing (D370).
    /// </remarks>
    [Fact]
    public void TheMarketerStocksTheCounterBeforeClearingABuffer()
    {
        SimConfig config = Config;
        SimLoop loop = Build(config);
        SimWorld world = loop.World;

        foreach (Household household in world.Households)
        {
            SetLarder(household, world.TargetFoodFor(household));
            household.Stockpile.Add(Goods.Firewood, VillageEconomy.FirewoodStoreWantedPerHousehold(config));
        }

        StoreBuilding market = world.AnyStoreOf(StoreKind.Market);
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        granary.Store.Receive(Goods.Produce, 400);
        Assert.Equal(0, market.Store[Goods.Produce]);

        Workplace farm = FarmFixtures.RaiseAFarm(world);
        farm.Store.Add(Goods.Produce, farm.Store.Capacity);
        Assert.True(world.BufferWorthClearing(farm), "the farm's buffer is not worth clearing, so there is nothing to order");

        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, kind == JobKind.Marketer ? 1 : 0);
        }

        // Watch the first leg the marketer takes.
        VillagerState? firstArrival = null;
        for (int tick = 0; tick < config.TicksPerSeason && firstArrival is null; tick++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (villager.State == VillagerState.StockingTheMarket)
                {
                    firstArrival = VillagerState.StockingTheMarket;
                }
                else if (villager.State == VillagerState.HaulingToStore && world.FindWorkplace(villager.WorkplaceId)?.Kind == JobKind.Marketer && villager.IsCarrying)
                {
                    firstArrival = VillagerState.HaulingToStore;
                }
            }
        }

        _output.WriteLine($"the marketer's first load went to: {firstArrival}");
        Assert.Equal(VillagerState.StockingTheMarket, firstArrival);
    }

    /// <summary>The quota counts the restock, so a village with a bare counter staffs somebody to fill it.</summary>
    [Fact]
    public void ABareCounterIsAnErrand()
    {
        SimConfig config = Config;
        SimWorld world = Build(config).World;

        foreach (Household household in world.Households)
        {
            SetLarder(household, world.TargetFoodFor(household));
            household.Stockpile.Add(Goods.Firewood, VillageEconomy.FirewoodStoreWantedPerHousehold(config));
        }

        StoreBuilding market = world.AnyStoreOf(StoreKind.Market);
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        market.Store.TryTake(Goods.Produce, market.Store[Goods.Produce]);
        market.Store.TryTake(Goods.Firewood, market.Store.Firewood);
        granary.Store.TryTake(Goods.Produce, granary.Store[Goods.Produce]);

        Assert.Equal(0, LabourQuota.MarketersWanted(world));

        granary.Store.Receive(Goods.Produce, 400);
        Assert.True(LabourQuota.MarketersWanted(world) > 0, "a bare counter with a stocked granary asked for nobody");

        Assert.True(world.SetMarketLimit(market, Goods.Produce, 0).Allowed);
        Assert.Equal(0, LabourQuota.MarketersWanted(world));
    }

    // ---------------------------------------------------------------
    //  What the deliveries were hiding
    // ---------------------------------------------------------------

    /// <summary>
    /// ⛔ A villager carrying the firewood home is not sent back for more — nobody ever carries
    /// more than an armful (D372).
    /// </summary>
    /// <remarks>
    /// Found by the build-queue guards going red: with no marketer topping larders up
    /// year-round, a household met autumn at zero firewood, and the emergency restock fired
    /// again every tick at the villager one tile from the door with the load in her arms — 320
    /// firewood carried, 630 in a larder that wanted 43, and the hands the builders needed on
    /// the wood chain instead. An invariant, so it is asserted as one: the arms never hold more
    /// than <c>carry_capacity</c>.
    /// </remarks>
    [Fact]
    public void NobodyEverCarriesMoreThanAnArmful()
    {
        SimConfig config = Config;
        SimLoop loop = Build(config);
        SimWorld world = loop.World;

        while (world.Clock.Season != Season.Fall)
        {
            loop.StepOnce();
        }

        world.AnyStoreOf(StoreKind.Warehouse).Store.Receive(Goods.Firewood, 600);
        foreach (Household household in world.Households)
        {
            household.Stockpile.TryTake(Goods.Firewood, household.Stockpile.Firewood);
        }

        int most = 0;
        int mostInALarder = 0;
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                int carried = 0;
                for (int g = 0; g < villager.Carried.Slots; g++)
                {
                    carried += villager.Carried[(Goods)g];
                }

                most = System.Math.Max(most, carried);
            }

            foreach (Household household in world.Households)
            {
                mostInALarder = System.Math.Max(mostInALarder, household.Stockpile.Firewood);
            }
        }

        // ⚠️ Under two armfuls, not one: a gather lands on top of whatever is already in the arms,
        // so a forager can come home with 41. The loop this guards read 320.
        int wanted = VillageEconomy.FirewoodStoreWantedPerHousehold(config);
        _output.WriteLine($"the most anybody carried: {most} (an armful is {config.CarryCapacity}, a gather at most {config.GatherYield}); the most firewood in a larder wanting {wanted}: {mostInALarder}");

        // ⚠️ A GATHER IS ONE LOAD, HOWEVER BIG (D386). The bar was two armfuls, and it held while
        // the fixture's derived `gather_yield` at its ring's density came in under eighty; the
        // lane priced into the walk (D386) took the yield past it and a single day's gathering
        // read as *armfuls piled on armfuls*. The claim is about loads on loads — a fetch on top
        // of a haul — so the bar is the bigger of two armfuls and the biggest single load a
        // trade puts in somebody's arms — and a tool in the hand makes that load a quarter
        // bigger (D391), so the bar is the gather with the tool counted.
        int biggestGather = config.GatherYield + (config.GatherYield * config.ToolYieldBonusPercent / 100);
        int oneLoad = System.Math.Max(config.CarryCapacity * 2, biggestGather);
        Assert.True(most <= oneLoad, $"somebody carried {most} — armfuls piled on armfuls");
        Assert.True(mostInALarder <= wanted + config.CarryCapacity, $"a larder wanting {wanted} firewood held {mostInALarder}");
    }

    /// <summary>⭐ One member of a household fetches at a time (D372) — the emergency's claim, on the ordinary trip.</summary>
    [Fact]
    public void OneFetcherPerHouseholdAtATime()
    {
        // The granary a walk away, so a trip lasts long enough to be seen.
        SimConfig config = Config with { GranaryX = 9, GranaryY = 7 };
        SimLoop loop = Build(config);
        SimWorld world = loop.World;
        world.AnyStoreOf(StoreKind.Granary).Store.Receive(Goods.Produce, 1000);

        int mostAtOnce = 0;
        int trips = 0;
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            // Every larder held at a quarter, so there is always a trip to make.
            foreach (Household household in world.Households)
            {
                SetLarder(household, world.TargetFoodFor(household) / 4);
            }

            loop.StepOnce();
            foreach (Household household in world.Households)
            {
                int fetching = 0;
                foreach (int id in household.MemberIds)
                {
                    Villager? member = world.FindVillager(id);
                    if (member is { Alive: true, State: VillagerState.FetchingFromStore })
                    {
                        fetching++;
                    }
                }

                trips += fetching;
                mostAtOnce = System.Math.Max(mostAtOnce, fetching);
            }
        }

        _output.WriteLine($"{trips} fetching-ticks in a season; at most {mostAtOnce} of one household out at once");
        Assert.True(trips > 0, "nobody fetched, so this proves nothing (D7)");
        Assert.Equal(1, mostAtOnce);
    }

    /// <summary>
    /// ⭐⭐ A top-up ENDS with the trip that brings the larder back to target — or fills what room
    /// it has — rather than chasing what the family eats while the last armful is carried home
    /// (D422, Joe's loop). An armful short of the whole keeps it going.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe: *"villagers get stuck in loops and not doing their jobs until i manually shuffle
    /// their jobs."* Measured in his own log and six villages: a fetch took exactly the shortfall
    /// it found at the counter, the family ate on the walk home, and the larder landed a meal or
    /// two short — still worth a trip, so D372's flag (cleared only AT target) never cleared. One
    /// household made **54 trips** to close a shortfall of 116, bringing in about what it ate.
    /// </para>
    /// <para>
    /// ⚠️ <b>Posed at the counter, not over a season, and that is measured:</b> a run from half a
    /// larder scored ZERO reds with this rule removed — the fixture's couples, and a posed family
    /// of four at 7 / 12 / 17 ticks, never eat a trip's worth on the walk home, so the loop never
    /// forms there. The six-village census in D422 is the behavioural evidence.
    /// </para>
    /// </remarks>
    [Fact]
    public void TheTripThatFillsTheLarderEndsTheTopUp()
    {
        SimWorld world = Build(Config).World;
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        granary.Store.Receive(Goods.Produce, 1000);
        Villager villager = world.Villagers.First(v => v.Alive && v.CanWork);
        Household home = world.HouseholdOf(villager);
        int target = world.TargetFoodFor(home);

        int Collect(int food, int firewoodOver)
        {
            villager.Carried.TryTake(Goods.Produce, villager.Carried[Goods.Produce]);
            SetLarder(home, food);
            home.Stockpile.TryTake(Goods.Firewood, home.Stockpile.Firewood);
            if (firewoodOver > 0)
            {
                home.Stockpile.Receive(Goods.Firewood, firewoodOver);
            }

            home.ToppingUpFood = true;
            villager.Position = granary.Position;
            BehaviorSystem.CollectForTest(world, villager);
            return world.FoodIn(villager.Carried);
        }

        // Twenty short: the trip carries the whole of it, and the run is over at the counter.
        int small = Collect(target - 20, 0);
        _output.WriteLine($"{home.Name} wants {target}: 20 short -> carried {small}, still topping up: {home.ToppingUpFood}");
        Assert.Equal(20, small);
        Assert.False(home.ToppingUpFood, "the trip that filled the larder left the top-up running — the treadmill");

        // A hundred short: an armful is not the whole, so the run goes on.
        int armful = Collect(target - 100, 0);
        _output.WriteLine($"100 short -> carried {armful}, still topping up: {home.ToppingUpFood}");
        Assert.Equal(Config.CarryCapacity, armful);
        Assert.True(home.ToppingUpFood, "an armful short of the whole ended the top-up");

        // A hundred short with room for only ten: all the room there is ends it too.
        int wall = home.Stockpile.Capacity - (target - 100) - 10;
        int roomed = Collect(target - 100, wall);
        _output.WriteLine($"100 short, room for 10 -> carried {roomed}, still topping up: {home.ToppingUpFood}");
        Assert.Equal(10, roomed);
        Assert.False(home.ToppingUpFood, "a trip that filled the larder's last room left the top-up running");

        // The hearth's run ends the same way: food at target, twenty firewood short, a counter with plenty.
        StoreBuilding market = world.AnyStoreOf(StoreKind.Market);
        market.Store.Receive(Goods.Firewood, 200);
        int allowance = VillageEconomy.FirewoodStoreWantedPerHousehold(Config);
        villager.Carried.TryTake(Goods.Produce, villager.Carried[Goods.Produce]);
        SetLarder(home, target);
        home.Stockpile.TryTake(Goods.Firewood, home.Stockpile.Firewood);
        home.Stockpile.Receive(Goods.Firewood, allowance - 20);
        home.ToppingUpFirewood = true;
        villager.Position = market.Position;
        BehaviorSystem.CollectForTest(world, villager);
        _output.WriteLine($"firewood 20 short of {allowance} -> carried {villager.Carried.Firewood}, still topping up: {home.ToppingUpFirewood}");
        Assert.Equal(20, villager.Carried.Firewood);
        Assert.False(home.ToppingUpFirewood, "the trip that filled the hearth's share left its top-up running");
    }

    /// <summary>
    /// ⭐ A load a housemate is carrying home is already in the larder, for the sum (D422) —
    /// nobody sets off for food that is on its way, and nobody picks it up twice at the counter.
    /// </summary>
    /// <remarks>
    /// D372's one-fetcher rule lets go the moment the fetcher turns for home, and the next member
    /// read the larder without that armful in it and went for the same shortfall; the second load
    /// did not fit and was walked back to storage (shipped 12345: 108 arrivals turned away holding
    /// 1,877 food in fifteen years). ⚠️ Counted rather than blocked — a shortfall bigger than the
    /// armful on its way still sends a second pair of hands (the last half of this guard).
    /// </remarks>
    [Fact]
    public void ALoadOnItsWayHomeCountsAsHeld()
    {
        SimWorld world = Build(Config with { GranaryX = 9, GranaryY = 7 }).World;
        StoreBuilding granary = world.AnyStoreOf(StoreKind.Granary);
        granary.Store.Receive(Goods.Produce, 1000);
        Household home = world.Households.First(h => h.MemberIds.Count(id => world.FindVillager(id) is { Alive: true, CanWork: true }) >= 2);
        var pair = home.MemberIds.Select(world.FindVillager).Where(v => v is { Alive: true, CanWork: true }).Take(2).ToList();
        Villager carrier = pair[0]!, second = pair[1]!;
        int target = world.TargetFoodFor(home);

        // The first is on the road home with an armful; the larder is thirty short of target — and
        // below the trigger once the armful is forgotten, so without the count a second trip fires.
        SetLarder(home, target / 2);
        carrier.State = VillagerState.TravelingHome;
        carrier.Carried.Receive(Goods.Produce, target - target / 2 - 30);
        home.ToppingUpFood = true;

        StoreBuilding? planned = BehaviorSystem.PlanFetchForTest(world, second);
        second.Position = granary.Position;
        BehaviorSystem.CollectForTest(world, second);
        int picked = world.FoodIn(second.Carried);
        _output.WriteLine($"{home.Name} wants {target}, holds {target / 2}, {world.FoodIn(carrier.Carried)} on its way home: "
            + $"the second plans {planned?.Name ?? "nothing"} and picks up {picked}");
        Assert.True(picked <= 30, $"the second picked up {picked} with only 30 left to want — the armful on the road counted for nothing");

        // And a shortfall bigger than the load on its way still sends somebody.
        second.Carried.TryTake(Goods.Produce, picked);
        carrier.Carried.TryTake(Goods.Produce, world.FoodIn(carrier.Carried));
        carrier.Carried.Receive(Goods.Produce, 10);
        home.ToppingUpFood = true;
        Assert.NotNull(BehaviorSystem.PlanFetchForTest(world, second));
    }

    /// <summary>
    /// ⭐ A fetch takes no more food than the larder has room for (D422) — food now reads the
    /// walls the way firewood has since D407, so nothing is carried home to be carried back.
    /// </summary>
    [Fact]
    public void AFetchTakesNoMoreFoodThanTheLarderHasRoomFor()
    {
        SimConfig config = Config with { GranaryX = 9, GranaryY = 7 };
        SimLoop loop = Build(config);
        SimWorld world = loop.World;
        world.AnyStoreOf(StoreKind.Granary).Store.Receive(Goods.Produce, 1000);
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, 0);
        }

        Household home = world.Households.Where(h => world.LivingMembersOf(h) > 0)
            .OrderByDescending(world.LivingMembersOf).First();
        int target = world.TargetFoodFor(home);
        Assert.True(home.Stockpile.Capacity != int.MaxValue, "the larder has no walls, so there is no room to respect");

        // Half a larder of food, and firewood stacked past its allowance into the rest of the
        // room: the trigger fires, and the room left is less than an armful and less than the shortfall.
        SetLarder(home, target / 2);
        int room = config.CarryCapacity / 2;
        home.Stockpile.Receive(Goods.Firewood, home.Stockpile.FreeSpace - room);
        Assert.True(room < target - target / 2, "the pose leaves more room than the shortfall, so the walls never bite");

        int turnedAway = 0;
        int mostHeld = 0;
        var was = new Dictionary<int, VillagerState>();
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            mostHeld = System.Math.Max(mostHeld, home.Stockpile.Held);
            foreach (int id in home.MemberIds)
            {
                if (world.FindVillager(id) is { Alive: true } member)
                {
                    // An ARRIVAL home — the walk over, not merely the home tile reached: since steady
                    // pace (D463) the last fraction of a tile to the door is walked, so somebody can
                    // stand on the home tile still travelling, food in arms, a tick from the larder.
                    if (was.TryGetValue(id, out VillagerState before) && before == VillagerState.TravelingHome
                        && member.State != VillagerState.TravelingHome
                        && member.Tile == home.HomeTile && world.FoodIn(member.Carried) > 0)
                    {
                        turnedAway++;
                    }

                    was[id] = member.State;
                }
            }
        }

        _output.WriteLine($"{home.Name}: {room} room against a shortfall of {target - target / 2}; "
            + $"{turnedAway} arrivals home still holding food; the larder peaked at {mostHeld} of {home.Stockpile.Capacity}");
        Assert.True(mostHeld > 0, "nothing happened (D7)");
        Assert.Equal(0, turnedAway);
    }

    private static void SetLarder(Household home, int food)
    {
        home.Stockpile.TryTake(Goods.Produce, home.Stockpile[Goods.Produce]);
        home.Stockpile.Add(Goods.Produce, food);
    }
}

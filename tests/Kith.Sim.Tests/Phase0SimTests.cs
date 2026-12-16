using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>Unit tests for the Phase 0 sim rules (spec §8).</summary>
public sealed class Phase0SimTests
{
    private static SimConfig Config => Phase0Fixtures.Plenty;

    // ---------------------------------------------------------------
    //  Clock
    // ---------------------------------------------------------------

    [Fact]
    public void Clock_StartsOnDayOneOfSpringYearOne()
    {
        SimClock clock = SimClock.FromTick(0UL, Config);

        Assert.Equal(1, clock.DayOfSeason);
        Assert.Equal(Season.Spring, clock.Season);
        Assert.Equal(1, clock.Year);
    }

    [Fact]
    public void Clock_RollsOverTicksIntoDays()
    {
        // 4 ticks per day, so tick 4 is day 2.
        Assert.Equal(1, SimClock.FromTick(3UL, Config).DayOfSeason);
        Assert.Equal(2, SimClock.FromTick(4UL, Config).DayOfSeason);
    }

    [Theory]
    [InlineData(0, Season.Spring)]
    [InlineData(60, Season.Summer)]   // 15 days x 4 ticks
    [InlineData(120, Season.Fall)]
    [InlineData(180, Season.Winter)]
    [InlineData(240, Season.Spring)]  // next year
    public void Clock_RollsOverDaysIntoSeasons(int tick, Season expected)
    {
        Assert.Equal(expected, SimClock.FromTick((ulong)tick, Config).Season);
    }

    [Fact]
    public void Clock_RollsOverSeasonsIntoYears()
    {
        Assert.Equal(1, SimClock.FromTick(239UL, Config).Year);
        Assert.Equal(2, SimClock.FromTick(240UL, Config).Year);
        Assert.Equal(3, SimClock.FromTick(480UL, Config).Year);
    }

    [Fact]
    public void Clock_IsAPureFunctionOfTheTick()
    {
        // Derived, not accumulated — so it cannot drift out of sync with the tick
        // no matter how the sim got there.
        for (ulong tick = 0; tick < 2_000; tick++)
        {
            Assert.Equal(SimClock.FromTick(tick, Config), SimClock.FromTick(tick, Config));
        }
    }

    [Fact]
    public void VillagerAges_OnTheirBirthday()
    {
        // ⚠️ RE-POSED (D468): this was `VillagerAges_OnTheYearBoundary`, and the year boundary is
        // exactly what stopped being the rule — a villager is a year older on their own birthday
        // (`names-and-birthdays.md §5`). The founder is born `founder_age` (here 0) years and a
        // hashed part of a year before the first tick, so the birthday falls inside Year 1.
        // Systems run for tick N and then the counter increments, so the step that first
        // processes the birthday tick is the one after the clock reads it.
        var (loop, _) = Phase0Fixtures.Build(Config);
        Villager villager = loop.World.Villager;
        long birthday = villager.BirthTick + Config.TicksPerYear;
        Assert.InRange(birthday, 1L, Config.TicksPerYear);

        loop.Step((int)birthday);
        Assert.Equal(0, villager.AgeYears);

        loop.StepOnce();
        Assert.Equal(1, villager.AgeYears);
    }

    // ---------------------------------------------------------------
    //  Hunger
    // ---------------------------------------------------------------

    [Fact]
    public void Hunger_AccruesPerTickAndClampsAtMax()
    {
        // Meals priced out of reach, so nothing interferes with the climb.
        //
        // ⚠️ AND THE PERSONAL RHYTHM OFF, because it starts a villager's hunger a few points
        // above zero (§3.5, D190) — people do not all get hungry at the same instant. **This
        // guard is about the arithmetic of the climb**, which needs a known starting point, and
        // a one-villager world has nobody to be staggered against anyway.
        SimConfig config = Config with { FoodPerMeal = 999, SeededRhythm = false };
        var (loop, _) = Phase0Fixtures.Build(config);

        loop.StepOnce();
        Assert.Equal(config.HungerPerTick, loop.World.Villager.Hunger);

        loop.Step(100);
        Assert.Equal(config.HungerMax, loop.World.Villager.Hunger);
    }

    [Fact]
    public void Eating_ConsumesStockpileAndReducesHunger()
    {
        var (loop, _) = Phase0Fixtures.Build(Config);
        SimWorld world = loop.World;

        // Run until the first meal is taken. Measured against food the villager can
        // reach — larder plus what is in their arms — because a meal may now come out
        // of either, and a villager carrying food while starving eats it (D30).
        int foodBefore = 0;
        for (int i = 0; i < 500; i++)
        {
            foodBefore = world.Stockpile[Goods.Produce] + world.Villager.CarriedProduce;
            loop.StepOnce();
            if (world.Villager.JustAte)
            {
                break;
            }
        }

        Assert.True(world.Villager.JustAte, "Expected the villager to eat within 500 ticks.");
        Assert.Equal(
            foodBefore - Config.FoodPerMeal,
            world.Stockpile[Goods.Produce] + world.Villager.CarriedProduce);
        Assert.True(world.Villager.Hunger < Config.EatThreshold);
    }

    [Fact]
    public void Eating_IsBlockedWhenTheStoreIsEmpty()
    {
        // Nothing to gather anywhere, so the store stays empty and hunger maxes out.
        SimConfig config = Config with { GatherYield = 1, FoodPerMeal = 999 };
        var (loop, _) = Phase0Fixtures.Build(config);

        loop.Step(50);

        Assert.Equal(config.HungerMax, loop.World.Villager.Hunger);
        Assert.False(loop.World.Villager.JustAte);
    }

    [Fact]
    public void Eating_PreemptsAnActionRatherThanWaitingForIt()
    {
        // The bug this guards: a round trip to the berry patch is longer than the
        // gap between meals, so a villager who cannot interrupt starves with a full
        // larder. Hunger must never reach max while food is in store.
        var (loop, _) = Phase0Fixtures.Build(Config);

        for (int i = 0; i < 5_000; i++)
        {
            loop.StepOnce();

            if (loop.World.Stockpile[Goods.Produce] >= Config.FoodPerMeal)
            {
                Assert.True(
                    loop.World.Villager.Hunger < Config.HungerMax,
                    $"Hunger hit max at tick {loop.World.Tick} with " +
                    $"{loop.World.Stockpile[Goods.Produce]} food in store.");
            }
        }
    }

    // ---------------------------------------------------------------
    //  Gathering
    // ---------------------------------------------------------------

    [Fact]
    public void Gathering_AddsYieldAfterGatherTicks()
    {
        var (loop, _) = Phase0Fixtures.Build(Config);

        // ⛔ WHAT WAS IN HAND BEFORE THE GATHER, because it stopped being nothing (D262).
        // A warm start never spent `cart_food`, so this fixture opened with empty stores and
        // *"what the villager has"* and *"what this trip brought back"* were the same number by
        // accident. The founder now walks to a stocked granary first, so the total is **457
        // where the trip is worth 67** — and a guard about one gather has no business asserting
        // the size of the founding cart. ⚠️ Sampled inside the loop, on the tick before the one
        // that gathers: a baseline taken at the founding would still be measuring the walk.
        int before = 0;

        // Food is carried now rather than banked where it is picked (D30), so the
        // yield lands in the villager's arms first and in the larder when they get
        // home. Both are the same gather; this waits for it to arrive.
        for (int i = 0; i < 100; i++)
        {
            before = loop.World.Villager.CarriedProduce + loop.World.Stockpile[Goods.Produce];
            loop.StepOnce();
            if (loop.World.Villager.TotalGathers > 0)
            {
                break;
            }
        }

        Assert.Equal(1, loop.World.Villager.TotalGathers);

        // ⚠️ AGAINST WHAT THIS HUT IS WORTH, NOT AGAINST THE CONFIG KEY. `gather_yield` is
        // the value of a trip at a FULLY WOODED ring; what a villager actually carries home
        // is that scaled by how wooded their own hut's ring is (`GatherYieldAt`), which is
        // the whole of "less trees, less food". Comparing against the raw key asserted the
        // yield of a hut standing in unbroken forest, which no hut ever is.
        Workplace hut = loop.World.Workplaces.Single(
            place => place.Kind == JobKind.Forager && !place.IsSite);

        // ⭐ In THIS villager's hands (D391): the founder takes a tool from the cart before the
        // first trip, and a tool adds its quarter to what the hut is worth.
        Assert.Equal(
            loop.World.WithTool(loop.World.Villager, JobKind.Forager, loop.World.GatherYieldAt(hut)),
            loop.World.Villager.CarriedProduce + loop.World.Stockpile[Goods.Produce] - before);
    }

    [Fact]
    public void Gathering_IsImpossibleInWinter()
    {
        var (loop, _) = Phase0Fixtures.Build(Config);

        // Run to the start of winter, then note the store and watch it only fall.
        while (!loop.World.Clock.IsWinter)
        {
            loop.StepOnce();
        }

        // Not one single gather. A trip already underway is abandoned the moment
        // the season turns — otherwise the life log announces "Foraging stops" and
        // then reports a gather on the next line.
        int gathersAtWinterStart = loop.World.Villager.TotalGathers;

        // The village's food, larder and stores together: since D385 a forager takes every load
        // to a store and the larder is what they fetch back to eat from, so the larder alone can
        // RISE over a winter while the village as a whole drains.
        // And what is in their arms (D386): a load picked on the last day of autumn is put down
        // in winter, and one load is more than a winter's eating for one — so the count that must
        // fall is everything the village has, carried included.
        // ⭐ Every edible good, not produce by name (7E, D1246): an autumn armful is nuts or roots now.
        int atWinterStart = loop.World.FoodIn(loop.World.Stockpile) + loop.World.FoodInGranaries()
            + loop.World.FoodIn(loop.World.Villager.Carried);

        while (loop.World.Clock.IsWinter)
        {
            loop.StepOnce();

            // The rule is that nobody GATHERS in winter — not that the larder can
            // never rise. Since goods are carried rather than banked where they are
            // picked (D30), a villager who was walking home when the season turned
            // arrives with an autumn armful and puts it away, which is honest. The
            // store growing is the delivery; what must not happen is a new gather.
            Assert.Equal(gathersAtWinterStart, loop.World.Villager.TotalGathers);
        }

        Assert.Equal(gathersAtWinterStart, loop.World.Villager.TotalGathers);
        Assert.True(
            loop.World.FoodIn(loop.World.Stockpile) + loop.World.FoodInGranaries()
                + loop.World.FoodIn(loop.World.Villager.Carried) < atWinterStart,
            "Winter should drain the village's food.");
    }

    [Fact]
    public void Gathering_StopsAtTheStockpileTarget()
    {
        var (loop, _) = Phase0Fixtures.Build(Config);
        loop.Step(2_000);

        // A gather can overshoot the target by one yield, but never more —
        // otherwise the villager is hoarding instead of resting.
        Assert.True(
            loop.World.Stockpile[Goods.Produce] <= Config.StockpileTarget + Config.GatherYield,
            $"Stockpile ran away to {loop.World.Stockpile[Goods.Produce]}.");
    }

    [Fact]
    public void Stockpile_NeverGoesNegative()
    {
        var (loop, _) = Phase0Fixtures.Build(Phase0Fixtures.Scarcity);

        for (int i = 0; i < 20_000; i++)
        {
            loop.StepOnce();
            Assert.True(loop.World.Stockpile[Goods.Produce] >= 0);
        }
    }

    // ---------------------------------------------------------------
    //  Death
    // ---------------------------------------------------------------

    [Fact]
    public void Starvation_FiresAtTheThresholdNotBefore()
    {
        // Boundary is >= (spec §11). With no food, hunger maxes at tick 10, and
        // death lands starvation_ticks later.
        SimConfig config = Config with { GatherYield = 1, FoodPerMeal = 999, StarvationTicks = 24 };
        var (loop, _) = Phase0Fixtures.Build(config);

        while (loop.World.Villager.TicksAtMaxHunger < config.StarvationTicks - 1)
        {
            loop.StepOnce();
        }

        Assert.True(loop.World.Villager.Alive, "Died one tick early.");

        loop.StepOnce();
        Assert.False(loop.World.Villager.Alive);
        Assert.Equal(CauseOfDeath.Starvation, loop.World.Villager.CauseOfDeath);
    }

    [Fact]
    public void OldAge_FiresAtTheDrawnLifespan()
    {
        var (loop, _) = Phase0Fixtures.Build(Config);
        int lifespan = loop.World.Villager.LifespanYears;

        Phase0Fixtures.RunUntilDeath(loop);

        Assert.Equal(CauseOfDeath.OldAge, loop.World.Villager.CauseOfDeath);
        Assert.Equal(lifespan, loop.World.Villager.AgeYears);
    }

    [Fact]
    public void LifespanVariance_StaysInTheConfiguredBand()
    {
        for (ulong seed = 1; seed <= 50; seed++)
        {
            var (loop, _) = Phase0Fixtures.Build(Config, seed);
            int lifespan = loop.World.Villager.LifespanYears;

            Assert.InRange(
                lifespan,
                Config.LifespanYearsBase - Config.LifespanYearsVariance,
                Config.LifespanYearsBase + Config.LifespanYearsVariance);
        }
    }

    [Fact]
    public void TheDead_StopActingEntirely()
    {
        var (loop, sink) = Phase0Fixtures.Build(Phase0Fixtures.Scarcity);
        Phase0Fixtures.RunUntilDeath(loop);

        ulong hashAtDeath = StateHash.Compute(loop.World);
        int foodAtDeath = loop.World.Stockpile[Goods.Produce];
        Point posAtDeath = loop.World.Villager.Position;

        int ageAtDeath = loop.World.Villager.AgeYears;
        int logAtDeath = Phase0Fixtures.LifeLog(sink).Count;

        loop.Step(2_000);

        Assert.Equal(VillagerState.Dead, loop.World.Villager.State);
        Assert.Equal(foodAtDeath, loop.World.Stockpile[Goods.Produce]);
        Assert.Equal(posAtDeath, loop.World.Villager.Position);

        // The clock keeps turning, but the story is over: no more ageing, and no
        // more narration. Otherwise the log announces winters to an empty house and
        // the age on screen drifts past the age in the epitaph.
        Assert.Equal(ageAtDeath, loop.World.Villager.AgeYears);
        Assert.Equal(logAtDeath, Phase0Fixtures.LifeLog(sink).Count);

        // Only the tick and clock advance after death, so the hash must change —
        // but nothing about the villager may.
        Assert.NotEqual(hashAtDeath, StateHash.Compute(loop.World));
    }

    [Fact]
    public void DeathIsRecordedWithATick()
    {
        var (loop, _) = Phase0Fixtures.Build(Phase0Fixtures.Scarcity);
        Phase0Fixtures.RunUntilDeath(loop);

        Assert.NotNull(loop.World.Villager.DiedAtTick);
        Assert.True(loop.World.Villager.DiedAtTick <= loop.World.Tick);
    }

    // ---------------------------------------------------------------
    //  Movement
    // ---------------------------------------------------------------

    [Fact]
    public void ManhattanDistance_IsIntegerOnly()
    {
        Assert.Equal(5, new GridPos(0, 0).ManhattanDistanceTo(new GridPos(5, 0)));
        Assert.Equal(7, new GridPos(0, 0).ManhattanDistanceTo(new GridPos(3, 4)));
        Assert.Equal(7, new GridPos(3, 4).ManhattanDistanceTo(new GridPos(0, 0)));
    }

    [Fact]
    public void StepToward_ClosesDistanceByExactlyOne()
    {
        var pos = new GridPos(0, 0);
        var target = new GridPos(3, 2);

        int distance = pos.ManhattanDistanceTo(target);
        while (pos != target)
        {
            pos = pos.StepToward(target);
            Assert.Equal(--distance, pos.ManhattanDistanceTo(target));
        }

        Assert.Equal(target, pos.StepToward(target));
    }

    [Fact]
    public void Villager_StaysWithinTheirWorld()
    {
        // Inside the valley, which is what "their world" means and what the villager
        // must never leave. It used to assert they stayed between home and the berry
        // patch, which was true when those were the only two places anyone went —
        // there is a granary and a warehouse to walk to now, and both are on the other side
        // of home.
        var (loop, _) = Phase0Fixtures.Build(Config);
        SimConfig config = Config;

        for (int i = 0; i < 3_000; i++)
        {
            loop.StepOnce();
            GridPos where = loop.World.Villager.Tile;

            Assert.InRange(where.X, config.MapMinX, config.MapMaxX);
            Assert.InRange(where.Y, config.MapMinY, config.MapMaxY);

            // And never on the water (D40), which is the stronger claim.
            Assert.NotEqual(Terrain.Water, loop.World.Map.TerrainAt(where));
        }
    }

    // ---------------------------------------------------------------
    //  Golden replay (spec §8)
    // ---------------------------------------------------------------

    [Fact]
    public void GoldenReplay_ASeededLifeIsReproducible()
    {
        // Locks the shipped tuning against silent behavioural drift. If this fails
        // after an intentional balance change, re-read the life log, confirm the new
        // story is the one you wanted, then update these numbers deliberately.
        //
        // ⚠️ RE-TAKEN (D466): naming takes no draw (`names-and-birthdays.md §3`), so seed 12345's
        // one founder is named by hash — Flintbrook, not Dorcas — and their lifespan is the stream's
        // first draw rather than its second: 48 years, not 45 (11,521 ticks, not 10,801). The same
        // life otherwise — old age, a winter survived for every year lived.
        // ⚠️ RE-TAKEN (D468): and they die on their own birthday, not at New Year — born 213 ticks
        // before the first (a hash of the seed and their id), so 48 years ends at 11,308, not 11,521 —
        // Day 8 of Spring in Year 48, with 47 winters behind them where the New-Year death had 48.
        var (loop, sink) = Phase0Fixtures.Build(Config, seed: 12345UL);
        int ticks = Phase0Fixtures.RunUntilDeath(loop);

        Villager villager = loop.World.Villager;

        Assert.Equal("Flintbrook", villager.Name);
        Assert.Equal(48, villager.LifespanYears);
        Assert.Equal(48, villager.AgeYears);
        Assert.Equal(CauseOfDeath.OldAge, villager.CauseOfDeath);
        Assert.Equal(11_308, ticks);
        Assert.Equal(47, villager.WintersSurvived);

        IReadOnlyList<string> log = Phase0Fixtures.LifeLog(sink);
        // Re-pinned (D882, `hud.md §14` step 9): the village of one's store holds its forty, so its line says so.
        Assert.StartsWith("Flintbrook begins with stores of 40 food", log[0], StringComparison.Ordinal); // no cart: a store
        Assert.EndsWith(". Spring, Year 1.", log[0], StringComparison.Ordinal);
        // ⚠️ THE ENDING, NOT THE LAST LINE — the third guard to want this, and all three for one
        // cause. Flintbrook masters foraging inside their forty-eight years, so the death is followed by
        // a line saying what went with her (`KnowledgeSystem` runs after `MortalitySystem`, by
        // design). **`log[^1]` quietly meant "the death" across this suite and now means "the
        // consequence"** — which is worth knowing before the next system appends anything.
        // ⚠️ And not the cemetery's moment (W4, D908), said after a village's first death — in a village of one, every death.
        Assert.Contains(
            "died of old age at 48",
            string.Join(" | ", log.Where(line => !line.Contains("the first this village has lost", StringComparison.Ordinal)).TakeLast(3)),
            StringComparison.Ordinal);
    }
}

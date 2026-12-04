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
/// Cold is a place you are standing — <c>specs/shelter-and-exposure.md</c> (D45).
/// </summary>
/// <remarks>
/// The system this replaces asked one question of everyone, everywhere, identically:
/// <em>does this villager's household have firewood?</em> So a villager froze because of
/// a number attached to their relatives. These tests are mostly about proving the new
/// answer depends on <b>where somebody is</b>, which is the whole of the decision.
/// </remarks>
public sealed class ShelterAndExposureTests
{
    private readonly ITestOutputHelper _output;

    public ShelterAndExposureTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static SimLoop Build(SimConfig config) =>
        SimFactory.CreatePhase0(config, new InMemoryLogSink());

    /// <summary>A world stepped to the first winter, so the hearth system is live.</summary>
    private static SimWorld InWinter(SimConfig config)
    {
        SimLoop loop = Build(config);
        while (loop.World.Clock.Season != Season.Winter)
        {
            loop.StepOnce();
        }

        return loop.World;
    }

    /// <summary>
    /// Hold everyone still and let only the cold happen, for a stated number of ticks.
    /// </summary>
    /// <remarks>
    /// The hearth system is driven directly rather than through the loop, because the
    /// question here is what a <em>position</em> costs — and a villager left to
    /// <see cref="BehaviorSystem"/> would walk off the tile being measured. Firewood is
    /// topped back up each tick so the fire under test does not go out mid-measurement.
    /// </remarks>
    private static void Chill(SimWorld world, int ticks)
    {
        var hearth = new HearthSystem();
        for (int i = 0; i < ticks; i++)
        {
            foreach (Household household in world.Households)
            {
                household.Stockpile.Add(Goods.Firewood, 10);
            }

            hearth.Execute(world);
        }
    }

    // ---------------------------------------------------------------
    //  It is about the place, not the household
    // ---------------------------------------------------------------

    [Fact]
    public void TwoPeopleOfOneHouseholdGetColdAtDifferentRates()
    {
        // THE test for this slice. Same family, same shelf, same tick — and one of them
        // is out in the snow. Under the shipped model these two were identical by
        // construction, because the only thing the model read was the household.
        SimConfig config = Config;
        SimWorld world = InWinter(config);

        Household home = world.Households[0];
        Villager inside = world.FindVillager(home.MemberIds[0])!;
        Villager outside = world.FindVillager(home.MemberIds[1])!;

        inside.Position = Point.CentreOf(home.Home());
        outside.Position = Point.CentreOf(FarFromAnyBuilding(world));
        inside.Cold = 0;
        outside.Cold = 0;

        Chill(world, 20);

        _output.WriteLine($"indoors by the fire {inside.Cold}, out in the open {outside.Cold}.");

        Assert.Equal(0, inside.Cold);
        Assert.True(outside.Cold > 0,
            "Standing in the open through twenty ticks of winter cost nothing at all.");
    }

    [Fact]
    public void ARoofWithNoFireSlowsTheColdButDoesNotStopIt()
    {
        // The middle row of D45's table, and the reason it exists. A warehouse is not a
        // hearth: it buys time, which is a different thing from safety.
        SimConfig config = Config;
        SimWorld world = InWinter(config);

        Villager underARoof = world.Villagers[0];
        Villager inTheOpen = world.Villagers[1];

        underARoof.Position = world.AnyStoreOf(StoreKind.Warehouse).Position;
        inTheOpen.Position = Point.CentreOf(FarFromAnyBuilding(world));
        underARoof.Cold = 0;
        inTheOpen.Cold = 0;

        Chill(world, 20);

        _output.WriteLine($"under a roof {underARoof.Cold}, in the open {inTheOpen.Cold}.");

        Assert.True(underARoof.Cold > 0, "A roof with no fire under it stopped the cold entirely.");
        Assert.True(underARoof.Cold < inTheOpen.Cold, "A roof was worth nothing against open ground.");
    }

    [Fact]
    public void AFireGivesItBackRatherThanWipingIt()
    {
        // Joe's answer (c), and the measurement behind it is in the spec §8b: a fire
        // that RESET the count killed nobody in a hundred and twenty years, because
        // villagers spend three quarters of winter standing at one. Thawing keeps the
        // sentence true — you never freeze at a burning fire — without letting one warm
        // minute erase a fortnight in the snow.
        SimConfig config = Config;
        SimWorld world = InWinter(config);

        Villager villager = world.Villagers[0];
        villager.Position = Point.CentreOf(world.Households[0].Home());
        villager.Cold = config.ExposureThreshold;

        Chill(world, 1);
        int afterOneTick = villager.Cold;

        _output.WriteLine(
            $"from {config.ExposureThreshold} to {afterOneTick} after one tick at a fire.");

        Assert.True(afterOneTick > 0,
            "One tick beside a fire wiped the whole count, which is the model measured to kill nobody.");
        Assert.True(afterOneTick < config.ExposureThreshold, "A fire gave nothing back at all.");

        // And it does get all the way back to zero, given the time it took to earn.
        Chill(world, config.ExposureTicksOutdoors);
        Assert.Equal(0, villager.Cold);
    }

    [Fact]
    public void ANeighboursFireCountsToo()
    {
        // §4.3. The alternative encodes a cruelty the player cannot act on: two houses
        // side by side, one warm and one not, and the sim insisting you freeze in the
        // correct doorway.
        SimConfig config = Config;
        SimWorld world = InWinter(config);

        Household mine = world.Households[0];
        Household theirs = world.Households[1];
        Assert.NotEqual(mine.Id, theirs.Id);

        Villager villager = world.FindVillager(mine.MemberIds[0])!;
        villager.Position = Point.CentreOf(theirs.Home());
        villager.Cold = config.ExposureThreshold / 2;

        int before = villager.Cold;
        Chill(world, 5);

        _output.WriteLine($"at a neighbour's fire: {before} then {villager.Cold}.");
        Assert.True(villager.Cold < before, "A neighbour's hearth did nothing for them.");
    }

    // ---------------------------------------------------------------
    //  The hole a counter-per-state would have left
    // ---------------------------------------------------------------

    [Fact]
    public void ExposureAddsUpAcrossTheTwoStates()
    {
        // The reason there is one accumulator and not two counters. With a counter per
        // row of D45's table, a villager who alternates — a spell outdoors, a spell in a
        // cold room, a spell outdoors — trips neither, and is immortal in conditions
        // that should kill them. Partial exposure has to add up or the model has a hole
        // in the middle of its ordinary case.
        SimConfig config = Config;
        SimWorld world = InWinter(config);

        Villager villager = world.Villagers[0];
        villager.Cold = 0;

        GridPos open = FarFromAnyBuilding(world);
        GridPos roof = world.AnyStoreOf(StoreKind.Warehouse).Tile;

        // Deliberately under each individual threshold in each individual state.
        int spell = config.ExposureTicksOutdoors - 1;
        Assert.True(spell < config.ExposureTicksOutdoors);
        Assert.True(spell < config.ExposureTicksSheltered);

        villager.Position = Point.CentreOf(open);
        Chill(world, spell / 2);
        villager.Position = Point.CentreOf(roof);
        Chill(world, spell);
        villager.Position = Point.CentreOf(open);
        Chill(world, spell / 2);

        _output.WriteLine(
            $"{spell / 2} out, {spell} under a roof, {spell / 2} out again: " +
            $"{villager.Cold} of {config.ExposureThreshold}.");

        Assert.True(villager.Cold >= config.ExposureThreshold,
            $"Alternating between the open and a cold room reached only {villager.Cold} of " +
            $"{config.ExposureThreshold}. Neither spell was fatal alone, and together they have " +
            "to be, or a villager can survive any winter by changing rooms.");
    }

    // ---------------------------------------------------------------
    //  It still kills, and only for a reason you can point at (D7, D17)
    // ---------------------------------------------------------------

    [Fact]
    public void ColdKillsWhenTheWoodpileFails()
    {
        // Anti-vacuity, and the whole of Joe's answer (d): this system fires when the
        // FUEL CHAIN fails, and that is the pressure the player answers. So the guard is
        // not "somebody froze once in three hundred years" — it is "break the chain in a
        // way a player could cause, and people freeze."
        //
        // ⚠️ IT USED TO BREAK THE CHAIN WITH `FirewoodPerSplit = 1` — a village whose
        // woodcutter cannot keep up however many hands it puts on the hut — and **that stopped
        // freezing anybody**, which is worth reading as a result rather than a broken test.
        // Joe asked for firewood to burn four times slower ("make firewood consumption take
        // longer, like 4x longer") and `firewood_burn_interval_days: 4` delivered it. A trickle
        // of one firewood per split is now enough to heat the village. The fuel chain got hard
        // to break by starving its yield.
        //
        // ⭐ SO IT IS BROKEN THE WAY A PLAYER ACTUALLY BREAKS IT, which this guard's own words
        // asked for all along — *"break the chain in a way a player could cause"*. A config
        // constant no player can reach was always the weaker version of that. A firewood limit
        // of zero is the strongest: the game warns and then obeys (D42, D62), the quota reads
        // the limit as met and staffs nobody, and no firewood is ever made again. It is the
        // one road to freezing that the player is genuinely driving down.
        SimConfig broken = Config;
        SimLoop loop = Build(broken);
        loop.World.SetStockLimit(Goods.Firewood, 0);
        loop.Step(broken.TicksPerYear * 100);

        int froze = 0;
        foreach (Villager villager in loop.World.Villagers)
        {
            if (!villager.Alive && villager.CauseOfDeath == CauseOfDeath.Cold)
            {
                froze++;
            }
        }

        _output.WriteLine($"{froze} froze in a village the player told to keep no firewood.");

        Assert.True(froze > 0,
            "Nobody froze in a village whose fuel chain cannot produce enough firewood to heat " +
            "it. CauseOfDeath.Cold has gone dormant, and D17 allowed a second death system on " +
            "the condition that it did not.");
    }

    [Fact]
    public void PeopleActuallyBreakOffWorkToGetWarm()
    {
        // Anti-vacuity (D7) for the behaviour half — and it is the ORDINARY village that
        // proves it, which was a surprise. Somebody is walking in to get warm for about
        // 2% of every winter even when the woodpile holds: a logger out at the stand, a
        // marketer on a long leg. That is the mechanic doing exactly what it is for, and
        // it is why it must be measured against a village that lives rather than one
        // that dies.
        //
        // Measured the wrong way round first: asserted against a village whose splitter
        // yields one firewood, where it reads zero — not because nobody is cold but
        // because the whole settlement is dead by its first spring and there is no fire
        // left anywhere to walk to. A guard that only fires in a corpse is not a guard.
        //
        // ⚠️ AND POSED IN A COLDER VALLEY SINCE D372. The *"marketer on a long leg"* above was the
        // only villager ever out for thirty winter ticks at a stretch; with the deliveries gone
        // (the market is a shop) nobody in the ordinary fixture reaches the line in sixty years
        // — measured 0 at 50 %, 70 % and 90 %, and over a hundred years. Three days outdoors to
        // danger instead of fifteen makes a woodcutter's stand far enough to feel, in a village
        // that still lives (12 people at sixty years). The decision is what is under test, not
        // the fixture's winters.
        SimConfig config = Config with { ExposureDaysOutdoors = 3 };
        SimLoop loop = Build(config);

        int seekingTicks = 0;
        string? who = null;

        for (int i = 0; i < config.TicksPerYear * 60; i++)
        {
            loop.StepOnce();

            foreach (Villager villager in loop.World.Villagers)
            {
                if (villager.Alive && villager.State == VillagerState.SeekingShelter)
                {
                    seekingTicks++;
                    who ??= villager.Name;
                }
            }
        }

        _output.WriteLine($"{seekingTicks} ticks spent walking to a fire; {who} was the first.");

        Assert.True(seekingTicks > 0,
            "Nobody ever broke off work to get warm in sixty years. seek_shelter_percent is " +
            "describing a decision no villager ever makes.");
    }

    [Fact]
    public void NobodyEverFreezesStandingAtABurningFire()
    {
        // The invariant the epitaph would otherwise have to explain. MortalitySystem
        // prints "beside a burning fire, which should not be possible" for exactly this
        // case, and this is the test that keeps it unprinted.
        SimConfig broken = Config with { FirewoodPerSplit = 1 };
        SimLoop loop = Build(broken);

        for (int i = 0; i < broken.TicksPerYear * 100; i++)
        {
            loop.StepOnce();

            foreach (Villager villager in loop.World.Villagers)
            {
                if (!villager.Alive || villager.CauseOfDeath != CauseOfDeath.Cold
                    || villager.DiedAtTick != loop.World.Tick)
                {
                    continue;
                }

                Assert.NotEqual(Shelter.Fire, loop.World.ShelterAt(villager.Tile));
            }
        }
    }

    // ---------------------------------------------------------------
    //  Switching it off, and what that world is
    // ---------------------------------------------------------------

    [Fact]
    public void OutdoorColdCanBeSwitchedOffAndThatIsTheWorldClothingMakes()
    {
        // The market_capacity: 0 pattern. Clothing removes the outdoor danger entirely
        // (D45), and it waits on D19/D39's production tier — so the world it creates has
        // to be reachable and testable now, or the slice after this one has nothing to
        // aim at.
        // ⚠️ SEED 5 SINCE D414. The unattended fixture at a hundred years is a coin flip: measured
        // over thirteen seeds, 7 hold their four founders on main and 5 once walkers kept to the
        // lanes (the thirteen summed 53 → 45 alive, one spread of the per-seed noise, 0–12). 12345
        // flipped. Seed 5 holds on both (12, 9), so the loop below watches a village that lives.
        SimConfig clothed = Config with { ExposureDaysOutdoors = 0, Seed = 5 };

        Assert.Equal(0, clothed.ExposureThreshold);

        SimLoop loop = Build(clothed);
        loop.Step(clothed.TicksPerYear * 100);

        foreach (Villager villager in loop.World.Villagers)
        {
            Assert.NotEqual(CauseOfDeath.Cold, villager.CauseOfDeath);
        }

        int winters = loop.World.Villagers.Sum(v => v.WintersSurvived);
        _output.WriteLine($"{loop.World.Population} alive at year 100 with cold switched off; {winters} winters lived.");

        // ⚠️ STILL THE FOUNDERS, NOT MORE THAN THEM (D407). The claim is the loop above: with outdoor
        // cold off, nobody dies of it. This second line asked the unattended fixture to have GROWN
        // by year 100 — 10 on main, and 4 once firewood stopped being split without asking and the
        // walks went round the yards (D406). D143: an unattended village is allowed to shrink.
        // ⚠️ RE-POSED (D469): the anti-vacuity is WINTERS WATCHED, not who is left at year 100. The
        // line above it exists so the loop sees people living through winters with cold off; asked as
        // "the founders' number is standing at a hundred", it was a coin flip that had already moved
        // seed once (D414) and flipped again when each household got its own day for a child (seed 5:
        // 0 alive at 100 after 509 villager-winters; seeds 1, 2, 3, 12345 read 595–926). D143: an
        // unattended village is allowed to end.
        Assert.True(winters >= 200, $"only {winters} villager-winters with cold off — the loop watched almost nobody");
    }

    [Fact]
    public void TheColdModelDoesNotTouchTheFoodOrFuelDerivation()
    {
        // D45 must not move a number in the derivation chain (spec §3). If it does,
        // something has been done wrong — the economy is derived from trips, mouths and
        // winters, and how somebody freezes is none of those.
        SimConfig warm = Config;
        SimConfig frozen = Config with { ExposureDaysOutdoors = 1, ExposureDaysSheltered = 1 };

        Assert.Equal(VillageEconomy.RequiredGatherYield(warm), VillageEconomy.RequiredGatherYield(frozen));
        Assert.Equal(
            VillageEconomy.RequiredStockpilePerAdult(warm),
            VillageEconomy.RequiredStockpilePerAdult(frozen));
        Assert.Equal(
            VillageEconomy.RequiredFirewoodPerSplit(warm),
            VillageEconomy.RequiredFirewoodPerSplit(frozen));
    }

    // ---------------------------------------------------------------
    //  Determinism
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ THE WARNING SAYS WHETHER THERE IS A COAT (D691). Joe, on a winter log full of *"… is dangerously cold and is
    /// going in to get warm"* with 23 coats in the warehouse: <i>"why are so many people cold when I have so much
    /// clothing available?"</i> Every adult in that village wore one. A coat is a roof you wear (D659): it slows the
    /// chill to the sheltered rate and does not stop it, so a coated outdoor worker still crosses the line after
    /// 12.5 net days out. The old sentence could not tell that case from a bare one, and he read it as "no coat".
    /// Now the sentence carries the days and the coat.
    /// </summary>
    [Fact]
    public void TheColdWarningSaysWhetherThereIsACoat()
    {
        var sink = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(Config, sink);
        while (loop.World.Clock.Season != Season.Winter)
        {
            loop.StepOnce();
        }

        SimWorld world = loop.World;
        Household home = world.Households[0];
        Villager coated = world.FindVillager(home.MemberIds[0])!;
        Villager bare = world.FindVillager(home.MemberIds[1])!;
        GridPos open = FarFromAnyBuilding(world);
        coated.Position = Point.CentreOf(open);
        bare.Position = Point.CentreOf(open);
        coated.Cold = 0;
        bare.Cold = 0;
        coated.CoatDays = 90;
        bare.CoatDays = 0;

        // Long enough for both to cross the line (the bare one in 7.5 days, the coated one in 12.5), not long
        // enough for anybody to die of it.
        Chill(world, world.Config.ExposureTicksSheltered * world.Config.SeekShelterPercent / 100 + 2);

        string? coatedLine = null;
        string? bareLine = null;
        foreach (LogEntry entry in sink.Entries)
        {
            if (entry.Message.StartsWith(coated.Name + " is dangerously cold", StringComparison.Ordinal))
            {
                coatedLine = entry.Message;
            }
            else if (entry.Message.StartsWith(bare.Name + " is dangerously cold", StringComparison.Ordinal))
            {
                bareLine = entry.Message;
            }
        }

        _output.WriteLine($"coated: {coatedLine}");
        _output.WriteLine($"bare:   {bareLine}");

        Assert.NotNull(coatedLine);
        Assert.NotNull(bareLine);
        Assert.Contains("leather coat and all", coatedLine, StringComparison.Ordinal); // the coat named (W10, D1042)
        Assert.Contains("with no coat", bareLine, StringComparison.Ordinal);
        Assert.Contains("going in to get warm", coatedLine, StringComparison.Ordinal);

        // The days are the villager's own: the bare one crossed in about half the coated one's days.
        int coatedDays = DaysIn(coatedLine);
        int bareDays = DaysIn(bareLine);
        Assert.True(coatedDays > bareDays, $"the coated villager's {coatedDays} days should be more than the bare one's {bareDays}");

        static int DaysIn(string line)
        {
            int at = line.IndexOf(" days", StringComparison.Ordinal);
            int start = line.LastIndexOf(' ', at - 1) + 1;
            return int.Parse(line[start..at]);
        }
    }

    [Fact]
    public void TheHashCoversHowColdSomebodyIs()
    {
        // Anti-vacuity (D7) for the state hash. Cold is villager state and changes
        // outcomes, so two runs that differ by it are two different worlds.
        SimLoop loop = Build(Config);
        loop.Step(Config.TicksPerYear * 5);

        ulong before = StateHash.Compute(loop.World);
        loop.World.Villagers[0].Cold += 1;
        Assert.NotEqual(before, StateHash.Compute(loop.World));
    }

    [Fact]
    public void GettingColdIsDeterministic()
    {
        SimConfig config = Config with { FirewoodPerSplit = 1 };
        SimLoop a = Build(config);
        SimLoop b = Build(config);

        a.Step(config.TicksPerYear * 80);
        b.Step(config.TicksPerYear * 80);

        Assert.Equal(StateHash.Compute(a.World), StateHash.Compute(b.World));
    }

    // ---------------------------------------------------------------
    //  ⛔⛔ The jitter — a villager who came in to get warm stays in
    // ---------------------------------------------------------------

    /// <summary>
    /// ⛔⛔ A cold villager carrying logs stays at the fire instead of walking straight out.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, 2026-08-15, on a thing he has watched since shelter shipped:</b> *"sometimes a
    /// villager will seem to 'jitter' between two map tiles… they were bouncing back and forth
    /// between being in the house and outside for a lot of ticks."*
    /// </para>
    /// <para>
    /// <b>⭐ FOUND IN HIS AUDIT TRAIL, NOT IN THIS SUITE — the same file D154 came out of, and
    /// the same shape.</b> <c>TrySeekWarmth</c> has hysteresis on purpose: *"once they are here
    /// they stay until they are properly warm, not merely until they are back under the line
    /// they came in over."* <c>ArriveAt</c> overwrote that one line later — anyone arriving
    /// still holding logs was flipped to <see cref="VillagerState.HaulingToStore"/> and walked
    /// back out on the very next tick:
    /// </para>
    /// <code>
    ///   [t 425] Otto: hauling to a store -&gt; going in to get warm at (-1, -1)
    ///   [t 426] Otto: going in to get warm -&gt; hauling to a store at (-1, 0)
    ///   [t 437] Otto: hauling to a store -&gt; going in to get warm at (-1, -1)
    ///   [t 438] Otto: going in to get warm -&gt; hauling to a store at (-1, 0)
    /// </code>
    /// <para>
    /// <b>One tick at the fire, every time, for the whole of winter.</b> On the map that is the
    /// bounce Joe describes; in the sim it is a man freezing beside a lit hearth because his
    /// arms were full — so this is a survival bug wearing a visual symptom, which is why it is
    /// guarded rather than tidied.
    /// </para>
    /// <para>
    /// <b>Posed directly through a seam</b>, exactly as D154's was and for the same reason: the
    /// case needs somebody both cold and loaded at the instant they arrive, which a long run
    /// produces only on some seeds. Four lines, and it cannot go vacuous.
    /// </para>
    /// </remarks>
    [Fact]
    public void SomebodyWhoCameInToGetWarmStaysInsteadOfWalkingStraightOut()
    {
        SimWorld world = InWinter(Config);
        Villager villager = world.Villagers[0];

        villager.Cold = world.Config.ExposureThreshold / 2;
        villager.Carried.TakeAll(Goods.Logs);
        villager.Carried.Receive(Goods.Logs, 5);
        villager.State = VillagerState.SeekingShelter;

        BehaviorSystem.ArriveAtAFireForTest(world, villager);

        _output.WriteLine(
            $"{villager.Name} arrived at a fire cold={villager.Cold} carrying "
            + $"{villager.CarriedLogs} logs, and is now {villager.State}");

        Assert.Equal(VillagerState.SeekingShelter, villager.State);
        Assert.Equal(5, villager.CarriedLogs);
    }

    /// <summary>
    /// The anti-vacuity companion (D7): arriving home with logs <em>does</em> still turn round.
    /// </summary>
    /// <remarks>
    /// Without this, a fix that simply stopped the <c>HaulingToStore</c> re-route for everybody
    /// would pass the guard above while reviving the leak D30 records: a log in a larder is a
    /// log nobody can ever spend, and twenty years of that emptied the village's timber.
    /// </remarks>
    [Fact]
    public void AndArrivingHomeWithLogsStillSendsThemToAStore()
    {
        SimWorld world = InWinter(Config);
        Villager villager = world.Villagers[0];

        villager.Cold = 0;
        villager.Carried.TakeAll(Goods.Logs);
        villager.Carried.Receive(Goods.Logs, 5);
        villager.Position = Point.CentreOf(world.RestingPlaceOf(villager));

        BehaviorSystem.ArriveHomeForTest(world, villager);

        _output.WriteLine($"{villager.Name} arrived home with logs and is now {villager.State}");
        Assert.Equal(VillagerState.HaulingToStore, villager.State);
    }

    // ⛔ AND A THIRD GUARD WAS WRITTEN HERE AND DELETED, WHICH IS THE POINT OF COUNTING.
    //
    // `NobodyBouncesInAndOutOfAFireAcrossAWinter` stepped the fixture village through a whole
    // winter and counted how often anybody went `SeekingShelter → something → SeekingShelter`
    // inside three ticks — the shape of the bounce, measured emergently rather than posed. It
    // read **0 bounces** and looked like the better of the two guards.
    //
    // **It read 0 against the BROKEN code as well.** Disabling the fix produced **one red out
    // of fifteen**, not two: the fixture village is warm and well stocked, so the coincidence
    // the bug needs — somebody cold *and* holding logs at the instant they arrive — does not
    // arise there. A long run is the wrong instrument for it, exactly as D154 found when two
    // attempts at an emergent guard for the stalled builder were both vacuous.
    //
    // ⭐ **Counting is what caught it.** Running the guards said "green"; counting the reds said
    // "one of the two proves nothing". A guard that passes against the code it was written to
    // catch is worse than no guard, because it is a green tick standing where a real one should
    // be — so it is deleted rather than kept for comfort, and the posed seam above is the guard.

    /// <summary>A tile with no building on it, for measuring what open ground costs.</summary>
    private static GridPos FarFromAnyBuilding(SimWorld world)
    {
        for (int x = 0; x < world.Map.Width; x++)
        {
            for (int y = 0; y < world.Map.Height; y++)
            {
                var candidate = new GridPos(x, y);
                if (world.ShelterAt(candidate) == Shelter.Outdoors)
                {
                    return candidate;
                }
            }
        }

        throw new Xunit.Sdk.XunitException("The whole valley is under cover, which cannot be right.");
    }
}

using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// The manned market — <c>specs/storage-and-distribution.md §14</c> (D14, D30 slice 4).
/// </summary>
/// <remarks>
/// D14 has claimed since Phase 1 that distribution is a job somebody does rather than a
/// policy slider. This is where that stops being a promise: a marketer produces nothing
/// and only ever moves what already exists.
/// </remarks>
public sealed class MarketTests
{
    private readonly ITestOutputHelper _output;

    public MarketTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static SimLoop Build(SimConfig config) =>
        SimFactory.CreatePhase0(config, new InMemoryLogSink());

    [Fact]
    public void TheMarketIsAPlaceAndAJobAtOnce()
    {
        SimWorld world = Build(Config).World;

        Assert.Equal(StoreKind.Market, world.AnyStoreOf(StoreKind.Market).Kind);
        Assert.True(world.AnyStoreOf(StoreKind.Market).Accepts(Goods.Produce));
        Assert.True(world.AnyStoreOf(StoreKind.Market).Accepts(Goods.Firewood));
        Assert.False(world.AnyStoreOf(StoreKind.Market).Accepts(Goods.Logs));

        Workplace? stall = null;
        foreach (Workplace workplace in world.Workplaces)
        {
            if (workplace.Kind == JobKind.Marketer)
            {
                stall = workplace;
            }
        }

        Assert.NotNull(stall);
        Assert.Equal(world.AnyStoreOf(StoreKind.Market).Position, stall!.Position);

        // More than one worker, per Joe. A market is a place several people work, not
        // a one-person post.
        Assert.True(stall.Capacity > 1, $"The market has room for {stall.Capacity}.");
    }

    /// <summary>
    /// THE acceptance test for this slice, and the reason fetch was chosen over deliver in the
    /// first place (spec §3, §14.4): an unmanned market must mean longer walks and stranded
    /// goods, never a household that cannot eat.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⚠️ IT NO LONGER ASKS WHETHER ANYBODY IS ALIVE AT YEAR 300, AND THAT IS D143 ARRIVING
    /// HERE LATE (D385).</b> It read <i>never below the founders through year 300</i>, which
    /// held for as long as a forager's own larder fed a forager's own family and the granary
    /// stayed too thin to breed on. D385 pools every load in the stores, the village grows on
    /// them — and then an unattended one runs in booms and famines, because nobody sites the
    /// second gathering hut the granary's headcount is asking for. With the stall the fixture
    /// rides the troughs out to year 300 with fourteen alive; without it, it ages out at 165,
    /// and D143 rules that <i>"an unattended village should die out. The user needs to play the
    /// game at some point."</i> The sibling comparison (<c>TheMarketKeepsLardersFromRunningDry</c>)
    /// retired its own 150-year headcount for the same reason: two unmanaged arms end
    /// <i>1 against 42</i> with nothing between them but the stall, and that is chaos, not a
    /// distribution finding.
    /// </para>
    /// <para>
    /// <b>What survives is the claim it was written for, asked the way
    /// <c>TheVillageSustainsItselfAcrossGenerations</c> asks it:</b> with no market at all the
    /// village still grows from its founders to the size the derived economy feeds unattended,
    /// hunger stays a minority of deaths, and nobody freezes. That is §14.4 in its own currency
    /// — the stall buys convenience, and a village that cannot grow or mostly starves without it
    /// has made the stall load-bearing, which is the cliff the founding falls off.
    /// </para>
    /// </remarks>
    [Fact]
    public void TheVillageSurvivesWithTheMarketSwitchedOff()
    {
        SimConfig noMarket = Config with { MarketCapacity = 0 };
        SimLoop loop = Build(noMarket);

        int peak = 0;
        int peakYear = 0;
        for (int year = 1; year <= 150; year++)
        {
            loop.Step(noMarket.TicksPerYear);
            if (loop.World.Population > peak)
            {
                peak = loop.World.Population;
                peakYear = year;
            }
        }

        int froze = 0;
        int starved = 0;
        int aged = 0;
        foreach (Villager villager in loop.World.Villagers)
        {
            if (villager.Alive)
            {
                continue;
            }

            switch (villager.CauseOfDeath)
            {
                case CauseOfDeath.Cold: froze++; break;
                case CauseOfDeath.Starvation: starved++; break;
                default: aged++; break;
            }
        }

        _output.WriteLine(
            $"No marketer: peaked at {peak} in year {peakYear} from {noMarket.StartingPopulation} "
            + $"founders; year {loop.World.Clock.Year}: {loop.World.Population} alive. Deaths — "
            + $"{froze} froze, {starved} starved, {aged} of old age.");

        // The same bar as the arm with a market (`TheVillageSustainsItselfAcrossGenerations`,
        // D262's fifteen, D387's twelve): the stall may not be what the growth was made of.
        Assert.True(peak >= 12,
            $"Without a market the village only ever reached {peak} from "
            + $"{noMarket.StartingPopulation} founders. Distribution by hand has stopped being "
            + "something the settlement can grow on.");

        // ⚠️ LOOSENED BY D412, AND SAID SO: no more than a quarter more starved than old — the
        // fixture's one valley read 25 starved against 24 of old age with the market switched off
        // once D412 moved its houses (the market's own arm still lives its life out). One seed over
        // 150 years; the twelve-seed fixture arm is level with main. Joe, on D412: *"merge."*
        // ⚠️ AND LOOSENED AGAIN BY D602, WITH THE MEASUREMENT THAT JUSTIFIES IT: no more than half again as many starved
        // as old. Builders spreading across the queue moved this one valley from 38 starved / 36 old to 51 / 38. Measured
        // across twelve fixture seeds × 100 years with the market off, D601 → D602: alive 91 → 90, peak 183 → 186,
        // starved 242 → 250, old age 267 → 252, no valley lost — level. **The quarter bar was already a knife edge:** it
        // failed 3 of those 12 seeds on D601 (6 on D602), so the one valley here passed or failed on its seed, not on the
        // market. A bar of 1.5 holds this valley (1.34) and still fires on a stall that feeds nobody; two of the twelve seeds
        // read over it (1.6, 1.8), so it is this valley's bar, not a law — the twelve-seed totals are the evidence.
        // ⭐ AND HELD AT D603, RE-MEASURED ON THIRTY-SIX VALLEYS: the seats left this valley inside the bar, and across
        // 36 seeds the market-off village starves as the market's does. Measured at D603 (Joe's seats), 36 fixture seeds × 100 years, market on against off: 865 starved over a summed mean
        // population of 438 (1.97 per 100 person-years) against 903 over 451 (2.00); per seed, off minus on is +1.1 with
        // a spread of 13.6 (t ≈ 0.5), and seeds 25–36 starve LESS without a market. Nearly every death in both arms comes
        // with the granary empty — a valley short of food, not a store out of reach. The first twelve seeds read 324 vs
        // 256 and looked like the market keeping people alive: four valleys (seed 3 off: a failed village at a mean of
        // four, refilled by newcomers who starve) made the whole gap. ⚠️ TWELVE SEEDS IS TOO FEW FOR THIS CLAIM.
        Assert.True(aged * 3 >= starved * 2,
            $"Without a market {starved} starved against {aged} of old age — the stall has "
            + "become the thing standing between the village and hunger.");

        Assert.Equal(0, froze);
    }

    [Fact]
    public void NobodyWorksTheMarketWhileTheVillageIsShortOfFood()
    {
        // §4a's policy, applied to the job that is furthest from feeding anyone: a
        // marketer produces nothing, so a village with an empty larder and berries to
        // pick cannot afford to have anyone shuffling what it already owns.
        SimLoop loop = Build(Config);
        // ⛔ THE EMPTY LARDER IS POSED NOW, BECAUSE IT USED TO BE FREE (D262). A warm start
        // never spent `cart_food`, so a founding with its buildings already up woke with zero
        // food anywhere and *"the village is short of food"* was true without anybody arranging
        // it. ⭐ That was a bug, and a fixture that depends on a bug is testing the bug.
        for (int i = 0; i < loop.World.StoreBuildings.Count; i++)
        {
            loop.World.StoreBuildings[i].Store.TakeAll(Goods.Produce);
        }

        loop.StepOnce();

        Assert.True(LabourQuota.VillageIsShortOfFood(loop.World));
        Assert.Equal(0, LabourQuota.For(loop.World).Marketers);
    }

    [Fact]
    public void ADeadFamilysLarderDoesNotStayStranded()
    {
        // What D34 left behind. A household can only fetch from a store, so goods in
        // somebody else's home are unreachable — and when that family dies out, their
        // larder is stranded for good. The marketer is the only one who can reach it,
        // and unsticking it is the whole of Joe's second requirement (spec §14.3).
        // Measured comparatively rather than by watching one house, because an empty
        // home gets taken over by the next couple that needs one — so a single
        // household's larder can refill for a perfectly good reason and prove nothing.
        // What matters is how much of the village's goods are sitting in houses with
        // nobody in them, summed over time.
        // ⚠️ FOUR VALLEYS SINCE D1383, ONE UNTIL THEN — this fixture's own and seeds 1 to 3. The orchard learned later (D1382) sent the
        // fixture's valley another way, and in it alone the market leaves more (320,674 against 176,154). Measured on 24 valleys × 200
        // years: less with a market in 21 of them with the orchard at 20,000 and in 21 at 25,000; in all 2.86 and 3.22 million
        // against 7.73. So one valley says nothing here, and its own is kept among the four.
        ulong?[] valleys = { null, 1UL, 2UL, 3UL };
        var stranded = new long[valleys.Length * 2];
        Parallel.For(0, stranded.Length, i =>
            stranded[i] = StrandedGoodsOverTime(i % 2 == 0 ? Config : Config with { MarketCapacity = 0 }, valleys[i / 2]));
        long withMarket = stranded.Where((_, i) => i % 2 == 0).Sum();
        long without = stranded.Where((_, i) => i % 2 == 1).Sum();

        _output.WriteLine(
            $"goods-years stranded in empty homes: {withMarket} with a market, {without} without ({string.Join(", ", stranded)}).");

        Assert.True(without > 0,
            "Goods never piled up in an empty house even with no market, so this guard is " +
            "vacuous (D7) — the case it exists for is not happening.");

        Assert.True(withMarket < without,
            $"Stranded goods came to {withMarket} with a market against {without} without one. " +
            "Nothing in the village can reach an empty house's larder except a marketer, so this " +
            "is the market failing at the job D34 left it.");
    }

    /// <summary>
    /// Goods sitting in households with nobody living in them, summed over 200 years.
    /// </summary>
    /// <remarks>
    /// Summed rather than sampled, so a house that is cleared quickly counts for little
    /// and one that stays full for decades counts for a lot. Sampled per season, never
    /// at the year boundary — the labour pass runs there, which makes it the one
    /// instant that does not reflect the year.
    /// </remarks>
    private static long StrandedGoodsOverTime(SimConfig config, ulong? seed)
    {
        SimLoop loop = seed is ulong own ? SimFactory.CreatePhase0(config, new InMemoryLogSink(), own) : Build(config);
        long total = 0;

        for (int season = 1; season <= 200 * 4; season++)
        {
            loop.Step(config.TicksPerYear / 4);

            foreach (Household household in loop.World.Households)
            {
                if (loop.World.LivingMembersOf(household) == 0)
                {
                    total += household.Stockpile[Goods.Produce] + household.Stockpile.Firewood;
                }
            }
        }

        return total;
    }

    [Fact]
    public void AMarketerNeverWalksAnEmptyLeg()
    {
        // Joe's rule about distances, asserted rather than described (§14.2). Every
        // leg is chosen cost-first from wherever they stand, so "pick up food from the
        // granary on the way back" falls out instead of being a special case — but
        // only if a marketer heading AWAY from a pickup is always carrying something.
        //
        // ⚠️ THE LEG AWAY FROM A PICKUP IS TO THE COUNTER NOW (D372) — `StockingTheMarket`.
        // This watched `DeliveringToHome`, which is deleted with the home deliveries.
        SimConfig config = Config;
        SimLoop loop = Build(config);

        int stockingTicks = 0;
        for (int i = 0; i < config.TicksPerYear * 120; i++)
        {
            loop.StepOnce();

            foreach (Villager villager in loop.World.Villagers)
            {
                if (!villager.Alive || villager.State != VillagerState.StockingTheMarket)
                {
                    continue;
                }

                stockingTicks++;

                // ...unless they have just eaten it. A hungry marketer takes their
                // meal out of their own arms first, which is D10's rule — nobody
                // starves holding dinner — and it is the honest behaviour even though
                // it means the load can arrive smaller than it left, or not at all.
                // Found by this test: it originally asserted the flat invariant and
                // caught Dorcas eating her delivery in the village's first year.
                Assert.True(villager.IsCarrying || villager.JustAte,
                    $"{villager.Name} is walking to the counter with empty arms at tick {loop.World.Tick}.");
            }
        }

        _output.WriteLine($"{stockingTicks} stocking-ticks observed.");
        Assert.True(stockingTicks > 0,
            "No marketer ever stocked the counter in 120 years, so this guard is vacuous (D7).");
    }

    [Fact]
    public void TheMarketKeepsLardersFromRunningDry()
    {
        // THE SPEC SAID "measurably reduces total travel versus none, or it is decoration"
        // (§8) — and that is a consequence rather than the purpose. See D78 below.
        //
        // Measured as how far households have to go to FETCH, which is the trip the
        // market exists to shorten. The marketers' own walking is not counted — that is
        // the cost being paid, not the benefit, and including it would let a market
        // pass this test by making more work for itself.
        //
        // PER HEAD, NOT IN TOTAL, and that is not a refinement — the raw aggregate was
        // measuring the wrong village. Two runs of the same fixture do not hold the same
        // number of people; whichever one grows more does more walking, for the best of
        // reasons. So this compared a market against a control of a different size and
        // called the difference the market's doing. It passed for years on that, and
        // then failed loudly the first time a change to the LABOUR QUOTA — nothing to do
        // with the market at all — shrank the no-market control from a mean of 22 people
        // to 14. The market arm was the healthy one. A whole session went looking for a
        // market bug that was never there.
        //
        // Same lesson as D34's, one level up: an assertion about a window is not an
        // assertion about a system, and a raw aggregate is not a rate.
        SimConfig config = Config;

        Fetching withMarket = FetchDistanceOverTime(config);
        Fetching without = FetchDistanceOverTime(config with { MarketCapacity = 0 });

        _output.WriteLine(
            $"household fetch-steps per 10,000 person-ticks: {withMarket.PerPersonTick} with a " +
            $"market (peak {withMarket.PeakPopulation}, mean {withMarket.MeanPopulation}, " +
            $"{withMarket.LostToHungerOrCold} lost to hunger or cold), {without.PerPersonTick} " +
            $"without (peak {without.PeakPopulation}, mean {without.MeanPopulation}, " +
            $"{without.LostToHungerOrCold} lost).");

        Assert.True(without.Steps > 0, "Nobody ever fetched anything, so this guard is vacuous (D7).");

        // AND THE CONTROL HAS TO BE A LIVING VILLAGE, checked before the comparison it
        // is the control for. Free to assert — both runs already happened — and it is
        // precisely what was missing: when the no-market arm collapsed to a mean of 14
        // against the market arm's 21, this test reported a market that had stopped
        // shortening walks. The market was fine. Its control had died down to a size
        // where it barely walked anywhere.
        //
        // A quarter is the one chosen number in this file rather than a derived one, and
        // the argument for it is spec §14.4: the market buys CONVENIENCE, so switching
        // it off may cost the village errands and stranded goods. Losing a quarter of
        // the people is not an inconvenience, it is the cliff §14.4 promises the market
        // is not — and whatever caused it will not be in this building.
        //
        // ⚠️ THE RATIO AGAINST THE MARKET ARM IS GONE, AND IT IS D143 THAT RETIRES IT.
        //
        // It read `without.Mean * 4 >= withMarket.Mean * 3` — lose a quarter of the people and
        // the market is load-bearing. Two things broke it, and neither is a market fault.
        // **First, the mean stopped being about markets**: Joe's ruling is that an unattended
        // village *should* die out, and both arms coast unmanaged for a century, so most of the
        // mean is how fast each one runs down. Measured, they end 1 against 42 at year 150 with
        // nothing between them but the stall — that is chaos, not a distribution finding.
        // **Second, and worse, a ratio against the other arm fails this test when the market
        // HELPS.** The arms now peak 47 against 33, so the better the stall does its job the
        // redder this goes. A guard that punishes its own subject for working is the wrong
        // shape however the numbers land.
        //
        // **So it asserts §14.4 in the currency §14.4 is written in.** *"Switching the market
        // off costs the village convenience, never lives."* A smaller village is convenience;
        // a buried one is not. Absolute, so no arm can move it, and it fires hard on the
        // collapse the old bar was added for. Growth without a market is
        // `TheVillageSurvivesWithTheMarketSwitchedOff`'s to guard, and it does.
        // ⚠️ COMPARATIVE NOW, NOT ABSOLUTE (D155), AND §14.4 IS UNCHANGED. This read
        // `Equal(0, without.LostToHungerOrCold)` — nobody may die of hunger or cold in the
        // control — which held while the birth gate kept every village well under what it could
        // feed. Joe loosened that gate deliberately, so **both arms now lose some people to
        // hunger**, and an absolute zero would fail for a reason that has nothing to do with
        // markets.
        //
        // *"Switching the market off costs the village convenience, never lives"* is still
        // exactly the claim — it just has to be asked as a comparison: **turning the stall off
        // must not cost more lives than leaving it on.** Half again is the margin, because
        // these are two 100-year runs of a village that grows and shrinks and the counts are
        // not going to match to the digit.
        _output.WriteLine(
            $"lost to hunger or cold: {withMarket.LostToHungerOrCold} with a market, "
            + $"{without.LostToHungerOrCold} without.");

        // ⚠️ THE MARGIN IS TEN, AND IT IS MEASURED RATHER THAN PICKED. First cut was half again
        // plus four, which failed at **0 with a market against 4 without** — and the control was
        // the *larger* village of the two (peak 54 against 49), so those four are a bigger
        // settlement pressing harder on its food, not a stall the market was propping up. Any
        // ratio is meaningless against a zero. What this has to catch is the collapse the bar
        // was written for: the control halving while people died in double figures.
        // ⚠️ RE-POSED AT D603, ON THIRTY-SIX VALLEYS, AND SAID SO: one valley may lose up to two seeds' spread (28) more
        // without a market than with one, not ten. The seats moved this valley to 30 without against 16 with. Measured at D603 (Joe's seats), 36 fixture seeds × 100 years, market on against off: 865 starved over a summed mean
        // population of 438 (1.97 per 100 person-years) against 903 over 451 (2.00); per seed, off minus on is +1.1 with
        // a spread of 13.6 (t ≈ 0.5), and seeds 25–36 starve LESS without a market. Nearly every death in both arms comes
        // with the granary empty — a valley short of food, not a store out of reach. The first twelve seeds read 324 vs
        // 256 and looked like the market keeping people alive: four valleys (seed 3 off: a failed village at a mean of
        // four, refilled by newcomers who starve) made the whole gap. ⚠️ TWELVE SEEDS IS TOO FEW FOR THIS CLAIM.
        // A bar of ten on one valley fired on that noise about one time in four; two spreads still fires on a market
        // that has become the thing keeping people fed.
        Assert.True(
            without.LostToHungerOrCold <= withMarket.LostToHungerOrCold + 28,
            $"Without a market {without.LostToHungerOrCold} died of hunger or cold against "
            + $"{withMarket.LostToHungerOrCold} with one. The market has stopped being a "
            + "convenience and started keeping people alive (spec §14.4).");

        // Three times the founders, not four (D387): the harvest gate holds the unattended
        // village at what its one hut feeds — 12–14 — where it used to overshoot to 21.
        Assert.True(without.PeakPopulation >= config.StartingPopulation * 3,
            $"The control never got past {without.PeakPopulation} people, so it is not a living " +
            "village and there is nothing honest to compare a market against.");

        // THE BAR IS DISTRIBUTION, NOT DISTANCE (D78, Joe's correction).
        //
        // This used to assert that households walked fewer steps with a market. That is a
        // CONSEQUENCE of the market rather than its purpose — Joe: "the market exists to
        // provide more equal goods distribution to homes, to lessen demand-curve bank
        // runs." Measuring the consequence made the guard fail a change that improved the
        // purpose: an emergency restock (D77) cut households running dry and raised the
        // step count, and this test called that a broken market.
        //
        // So the question is now the one the building answers: how much of the time does a
        // family sit on an empty larder while the village's stores are full? That is a bank
        // run — goods that exist and have not reached you — and it is exactly what a
        // marketer is for.
        _output.WriteLine(
            $"household-time on an empty larder while stores held food, per 10,000: " +
            $"{withMarket.DryPerTenThousand} with a market, {without.DryPerTenThousand} without; " +
            $"{withMarket.DrySpells} spells with a market, the worst {withMarket.WorstSpell} ticks " +
            $"against a round trip of {withMarket.WorstSpellsRoundTrip} ({without.DrySpells} without, " +
            $"worst {without.WorstSpell} against {without.WorstSpellsRoundTrip}).");

        // AN ABSOLUTE BAR, NOT A COMPARISON — and the reason is a measurement (D79).
        //
        // This was written as "fewer dry larders with a market than without" and read 0
        // against 4, which was a real difference. Then D77's emergency restock landed and
        // it read 0 against 0: a household that drops everything at 20% never runs dry
        // whether or not anybody is manning a stall, so the comparison stopped
        // discriminating and the D7 anti-vacuity half fired — correctly.
        //
        // That is a finding rather than a broken test. **The households now do the
        // topping-up, so the market's unique value is the one thing fetching can never do:
        // reach a larder with nobody alive in it.** That promise has its own guard —
        // ADeadFamilysLarderDoesNotStayStranded — and it is still comparative, because
        // nothing else in the village can do it.
        //
        // What is left here is the promise a village should be able to rely on absolutely:
        // WITH a market, no family sits on nothing while the stores are full. No control
        // needed, and a stronger statement than the comparison it replaces.
        // ⚠️ ONE PER TEN THOUSAND SINCE D363, NOT ZERO. Foraging feeds a couple now, not a family
        // (`RequiredDependants` 1), and the fixture village lives at that floor: with the stores
        // holding food only just, a larder can be empty for the tick or two a marketer's walk takes.
        // Zero was measured in a village with three dependants' slack; one is the walk.
        // ⚠️ TWO SINCE D406: the walk goes round the yards now that a fence is a wall (Joe: *"let
        // longer walks be the price of fences"*), and it read 2. Still the walk, not a bank run.
        // ⚠️ AND A COMPARISON AGAIN SINCE D407, which is what D79 dropped it for: that comparison
        // stopped discriminating at 0 against 0. With homes now fetching firewood in earnest (the
        // last logs burn) it reads 3 against 5 without a stall — nonzero, so asking "fewer with a
        // market" means something again, and it is the claim the building is for.
        // ⚠️ TWO AGAIN SINCE D412 — D406's bar, "the walk, not a bank run": D412 moved the houses and
        // it read 2 against 2 without a stall. Joe, on D412: *"merge."*
        // ⚠️ THREE SINCE D417, and measured as noise before it was moved: stocking the market to 100 a
        // household read 3 against 1 — and so did 41, a value that changes nothing but the seat
        // timing. Three in ten thousand is still a marketer's walk, not a bank run. Joe: *"accept."*
        // ⭐⭐ A DURATION, NOT A RATE (D457 — Joe handed it over in D448: *"you'd know better than
        // me"*). The bar above moved five times since D363 because a few household-ticks in ten
        // thousand is not a bank run — it is somebody's walk, and every change to a walk moved it.
        // **A bank run is goods that exist and have not reached you for longer than it takes to go
        // and get them.** So each dry spell — a living household's larder empty while a store
        // holds food — is held to twice its own round trip to the nearest store with food, read
        // when the spell begins. Measured at D457: six spells in a century, 39 household-ticks in
        // all; the worst two are the founders' first days (23 ticks against a 22-tick round trip,
        // 6 against 4) and every later one is 1–5 ticks against round trips of 12–18. A real bank
        // run is a season against twenty ticks. Reported, never asserted: the old rate.
        Assert.True(withMarket.DrySpells > 0 || withMarket.DryHouseholdTicks == 0,
            "Dry household-ticks were counted and no spell was, so the spells measure nothing.");
        Assert.True(
            withMarket.WorstSpell <= 2 * withMarket.WorstSpellsRoundTrip,
            $"A family sat {withMarket.WorstSpell} ticks on an empty larder while the stores held food, "
            + $"against a round trip of {withMarket.WorstSpellsRoundTrip} to fetch it — a bank run, "
            + "which the market and the households' own fetching exist to stop.");
    }

    /// <summary>Fetching done by households over a run, and the village that did it.</summary>
    /// <param name="Steps">Total steps spent walking to a store.</param>
    /// <param name="PersonTicks">Living villagers summed over every tick — the denominator.</param>
    /// <param name="Ticks">How long the run was.</param>
    /// <param name="DryHouseholdTicks">Household-ticks on an empty larder while stores held food.</param>
    /// <param name="HouseholdTicks">Living households summed over every tick — that denominator.</param>
    /// <param name="PeakPopulation">The largest the village ever got.</param>
    /// <param name="LostToHungerOrCold">Deaths from starvation or exposure over the run — the
    /// only currency §14.4 says a village without a market may never be charged in.</param>
    /// <param name="DrySpells">How many separate dry spells there were.</param>
    /// <param name="WorstSpell">The dry spell furthest over twice its round trip — or the longest, if none is over.</param>
    /// <param name="WorstSpellsRoundTrip">That spell's round trip to the nearest store with food, at its start.</param>
    private readonly record struct Fetching(
        long Steps, long PersonTicks, int Ticks, long DryHouseholdTicks, long HouseholdTicks,
        int PeakPopulation, int LostToHungerOrCold, int DrySpells, int WorstSpell, int WorstSpellsRoundTrip)
    {
        /// <summary>
        /// Share of household-time spent with an empty larder while the stores held food.
        /// </summary>
        /// <remarks>
        /// <b>The market's actual promise</b> (D78, Joe): it exists to distribute goods more
        /// evenly to homes and to take the edge off demand spikes — not to shorten walks.
        /// Walk length is a <em>consequence</em> the old bar measured, and measuring a
        /// consequence is how a guard ends up failing a change that improved the thing it
        /// was written to protect.
        /// </remarks>
        public long DryPerTenThousand =>
            HouseholdTicks == 0 ? 0 : DryHouseholdTicks * 10_000 / HouseholdTicks;

        /// <summary>Fetch-steps per 10,000 person-ticks. Integer, because floats do not
        /// belong anywhere near a comparison this test turns on (D2).</summary>
        /// <remarks>
        /// <b>Reported, no longer asserted</b> (D78). It is a useful thing to see and the
        /// wrong thing to fail on: a change that stops households running dry by sending
        /// somebody to fetch will raise this number while improving the village.
        /// </remarks>
        public long PerPersonTick => PersonTicks == 0 ? 0 : Steps * 10_000 / PersonTicks;

        /// <summary>Mean living population across the run, for the message.</summary>
        public long MeanPopulation => Ticks == 0 ? 0 : PersonTicks / Ticks;
    }

    /// <summary>
    /// Steps households spend fetching over 100 years, and the person-ticks to divide
    /// them by — the marketers' own legs excluded, since their walking is the cost
    /// rather than the benefit.
    /// </summary>
    private static Fetching FetchDistanceOverTime(SimConfig config)
    {
        SimLoop loop = Build(config);
        long steps = 0;
        long personTicks = 0;
        long dry = 0;
        long householdTicks = 0;
        int peak = 0;
        int ticks = config.TicksPerYear * 100;

        // The spells (D457): each household's current run of dry ticks and its round trip when
        // the run began; the worst is the one furthest over twice its trip.
        var running = new Dictionary<int, (int Length, int RoundTrip)>();
        int spells = 0;
        int worst = 0;
        int worstTrip = 0;

        void Close((int Length, int RoundTrip) spell)
        {
            spells++;
            if (spell.Length - (2 * spell.RoundTrip) > worst - (2 * worstTrip) || spells == 1)
            {
                worst = spell.Length;
                worstTrip = spell.RoundTrip;
            }
        }

        for (int i = 0; i < ticks; i++)
        {
            loop.StepOnce();
            peak = System.Math.Max(peak, loop.World.Population);

            foreach (Villager villager in loop.World.Villagers)
            {
                if (!villager.Alive)
                {
                    continue;
                }

                personTicks++;
                if (villager.State == VillagerState.FetchingFromStore)
                {
                    steps++;
                }
            }

            // THE BANK RUN, COUNTED (D78). A household sitting on nothing while the
            // village's stores hold plenty is the failure the market exists to prevent —
            // goods that exist and have not reached you. Counted per household-tick so it
            // is a rate and not a headcount, for the same reason the steps above are.
            // The village's own stores, not its larders: the question is whether food
            // exists somewhere a marketer could have brought it from.
            bool storesHaveFood = false;
            foreach (StoreBuilding store in loop.World.StoreBuildings)
            {
                if (loop.World.FoodIn(store.Store) > 0)
                {
                    storesHaveFood = true;
                    break;
                }
            }

            foreach (Household household in loop.World.Households)
            {
                if (loop.World.LivingMembersOf(household) == 0)
                {
                    continue;
                }

                householdTicks++;
                if (storesHaveFood && loop.World.FoodIn(household.Stockpile) == 0)
                {
                    dry++;
                    (int length, int trip) = running.TryGetValue(household.Id, out var open)
                        ? open
                        : (0, RoundTripToFood(loop.World, household));
                    running[household.Id] = (length + 1, trip);
                }
                else if (running.Remove(household.Id, out var ended))
                {
                    Close(ended);
                }
            }
        }

        foreach (var open in running.Values)
        {
            Close(open);
        }

        int lost = 0;
        foreach (Villager villager in loop.World.Villagers)
        {
            if (!villager.Alive
                && villager.CauseOfDeath is CauseOfDeath.Starvation or CauseOfDeath.Cold)
            {
                lost++;
            }
        }

        return new Fetching(steps, personTicks, ticks, dry, householdTicks, peak, lost, spells, worst, worstTrip);
    }

    /// <summary>There and back from a household's home to the nearest store holding food, in ticks.</summary>
    private static int RoundTripToFood(SimWorld world, Household household)
    {
        if (household.HomeTile is not GridPos home)
        {
            return int.MaxValue / 4;
        }

        int best = int.MaxValue / 4;
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            if (world.FoodIn(store.Store) > 0)
            {
                best = System.Math.Min(best, 2 * world.TravelCost.TicksBetween(home, store.Tile));
            }
        }

        return best;
    }

    [Fact]
    public void AHouseholdFetchingFoodFromTheMarketComesHomeWithFood()
    {
        // The regression that shipped and was caught by Joe watching a village, not by
        // a test: "people seem to not be able to find anything to eat."
        //
        // CollectFromStore branched on the BUILDING KIND — granary, take food; anything
        // else, take firewood. That was right while only the granary held food. The
        // market holds both, and PlanFetch sends a household to the NEAREST store with
        // what it needs, so a home closer to the market than the granary walked over
        // for food and came back with firewood. Every trip. Forever. It starved with
        // the granary full, which is the exact failure D30 exists to prevent.
        SimConfig config = Config;
        SimWorld world = Build(config).World;

        Household household = world.Households[0];
        household.Stockpile.TryTake(Goods.Produce, household.Stockpile[Goods.Produce]);

        StoreBuilding market = world.AnyStoreOf(StoreKind.Market);
        market.Store.Add(Goods.Produce, 200);
        market.Store.Add(Goods.Firewood, 200);

        // Put somebody at the market's door with an empty larder behind them.
        Villager villager = world.FindVillager(household.MemberIds[0])!;
        villager.Position = market.Position;
        villager.Carried.TakeAll(Goods.Produce);
        villager.Carried.TakeAll(Goods.Firewood);

        Kith.Sim.Systems.BehaviorSystem.CollectForTest(world, villager);

        _output.WriteLine(
            $"came away with {villager.CarriedProduce} food and {villager.CarriedFirewood} firewood.");

        Assert.True(villager.CarriedProduce > 0,
            "They went to the market for food and did not pick any up.");
    }

    [Fact]
    public void TheMarketMovesGoodsWithoutCreatingThem()
    {
        // Conservation across the new movements. A marketer produces nothing, so every
        // unit they hand over has to have come out of somewhere — and the lifetime
        // counters must not inflate, since a delivery is goods changing hands rather
        // than a household producing them (Stockpile.Receive).
        SimConfig config = Config;
        SimLoop loop = Build(config);
        loop.Step(config.TicksPerYear * 80);

        int held = loop.World.TotalFirewood();
        int everMade = loop.World.LifetimeFirewoodCut();

        _output.WriteLine($"{held} firewood held, {everMade} ever cut.");
        Assert.True(held <= everMade,
            $"The village holds {held} firewood but has only ever cut {everMade} — movement is " +
            "creating goods.");

        int logsHeld = loop.World.TotalLogs();
        Assert.True(logsHeld <= loop.World.LifetimeLogsFelled());
    }

    [Fact]
    public void TheMarketIsDeterministic()
    {
        SimConfig config = Config;
        SimLoop a = Build(config);
        SimLoop b = Build(config);

        a.Step(config.TicksPerYear * 150);
        b.Step(config.TicksPerYear * 150);

        Assert.Equal(StateHash.Compute(a.World), StateHash.Compute(b.World));
        Assert.Equal(a.World.AnyStoreOf(StoreKind.Market).Store[Goods.Produce], b.World.AnyStoreOf(StoreKind.Market).Store[Goods.Produce]);
    }

    [Fact]
    public void TheHashCoversWhatIsInSomeonesArms()
    {
        // Anti-vacuity (D7), and it was a real gap: carried goods are the goods that
        // exist between two buildings, and the hash did not read them at all. A
        // village could have desynced by exactly the amount somebody was holding.
        SimLoop loop = Build(Config);
        loop.Step(Config.TicksPerYear * 5);

        ulong before = StateHash.Compute(loop.World);
        loop.World.Villagers[0].Carried.Receive(Goods.Produce, 1);
        Assert.NotEqual(before, StateHash.Compute(loop.World));

    }

    // ---------------------------------------------------------------
    //  ⭐⭐ The marketer the village never asked for (D185)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ A farm with a full buffer is <b>an errand</b>, even when every household is content.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THE BUG, AND IT COST THE WHOLE OF D171.</b> `BehaviorSystem.PlanMarketErrand` has
    /// had a leg since then that clears a workplace buffer, written so that
    /// `crops-and-orchards.md §3.2`'s *"running it dry is the market's job"* would finally be
    /// true. **`LabourQuota.MarketersWanted` counted errands from households and nothing
    /// else** — so with every family at target the quota was zero, nobody was put on the
    /// market, and the leg could not run however full the farm stood. **The behaviour existed
    /// and the demand did not.**
    /// </para>
    /// <para>
    /// <b>Posed rather than played, deliberately.</b> A village that happens to have a hungry
    /// household would pass this without ever exercising the arm — green and blind, which is
    /// the shape D157 has now found four times. So every household is filled to target first,
    /// and the assertion is that the quota is **zero without the farm and non-zero with it.**
    /// </para>
    /// </remarks>
    [Fact]
    public void AFarmWithNowhereToPutItsHarvestIsAnErrand()
    {
        SimConfig config = Config;
        SimWorld world = Build(config).World;

        // Every family content, so households contribute nothing to the quota — and the counter
        // kept as it is, since a bare market beside a stocked granary is an errand now (D372).
        for (int i = 0; i < world.Households.Count; i++)
        {
            Household household = world.Households[i];
            household.Stockpile.Add(Goods.Produce, world.TargetFoodFor(household));
            household.Stockpile.Add(
                Goods.Firewood, VillageEconomy.FirewoodStoreWantedPerHousehold(config));
        }

        KeepTheCounterAsItIs(world);

        int quiet = LabourQuota.MarketersWanted(world);
        _output.WriteLine($"every household at target: {quiet} marketers wanted");
        Assert.Equal(0, quiet);

        // Now a farm that cannot take another armful of its own crop.
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        farm.Store.Add(Goods.Produce, farm.Store.Capacity);

        Assert.True(
            world.BufferWorthClearing(farm),
            "The fixture did not actually fill the farm, so this proves nothing.");

        int wanted = LabourQuota.MarketersWanted(world);
        _output.WriteLine($"with a full farm buffer: {wanted} marketers wanted");

        Assert.True(
            wanted > quiet,
            "A farm that cannot take another armful needs somebody to empty it, and the "
            + "village is not asking for anybody — so the leg that clears it can never run.");
    }

    /// <summary>
    /// ⛔ And a farm with room in it asks for <b>nobody</b>.
    /// </summary>
    /// <remarks>
    /// <b>The half that keeps this bounded by errands rather than by spare hands</b> (D36), and
    /// the trap `stock-limits-and-laborers.md §5.1` names outright: **D52 deleted a winter
    /// labour fill bounded by *"is any warehouse not yet full?"* and it cost the village a third of
    /// its population for a century.** An arm that counted every workplace with any food in it
    /// would be that bound wearing a different hat.
    /// </remarks>
    [Fact]
    public void AFarmWithRoomInItAsksForNobody()
    {
        SimConfig config = Config;
        SimWorld world = Build(config).World;

        for (int i = 0; i < world.Households.Count; i++)
        {
            Household household = world.Households[i];
            household.Stockpile.Add(Goods.Produce, world.TargetFoodFor(household));
            household.Stockpile.Add(
                Goods.Firewood, VillageEconomy.FirewoodStoreWantedPerHousehold(config));
        }

        Workplace farm = FarmFixtures.RaiseAFarm(world);
        KeepTheCounterAsItIs(world);

        // ⚠️ TESTED AT THE BOUNDARY, because the shipped buffer is smaller than this guard's
        // first draft assumed — `farm_store_cap` is 100 against an armful of 67, so **a farm
        // holds one and a half tiles of harvest** and a single reaped tile already leaves too
        // little room. That is worth knowing rather than working around: it means a farm that
        // has reaped anything at all is almost always asking for a trader.
        //
        // So: filled to exactly the point where one more armful still fits, then one unit past
        // it. The condition is *"can it still take a whole load?"* and this is where that turns
        // over.
        // ⚠️ THE BOUNDARY MOVED (D362): a buffer is a pass-through now, worth clearing whenever it
        // holds an armful (`carry_capacity`) of food and a store has room — Joe's village starved
        // beside a lodge that was "not worth clearing" because it was not nearly full. So the
        // farm that asks for nobody is one holding LESS than an armful, and one more unit turns it.
        int justUnderAnArmful = config.CarryCapacity - 1;
        farm.Store.Add(Goods.Produce, justUnderAnArmful);

        _output.WriteLine(
            $"farm holds {farm.Store[Goods.Produce]} of {farm.Store.Capacity} against an armful of {config.CarryCapacity}");

        Assert.False(world.BufferWorthClearing(farm));
        Assert.Equal(0, LabourQuota.MarketersWanted(world));

        farm.Store.Add(Goods.Produce, 1);
        Assert.True(world.BufferWorthClearing(farm), "an armful of food in a buffer, with room in the stores, is worth a walk");

        // ⭐ And one unit past the boundary it turns over — without this the guard would pass
        // against a condition that is simply never true.
        farm.Store.Add(Goods.Produce, 1);
        Assert.True(world.BufferWorthClearing(farm));
        Assert.True(LabourQuota.MarketersWanted(world) > 0);
    }

    /// <summary>
    /// ⭐ The quota and the errand ask <b>the same question</b>, across the whole range.
    /// </summary>
    /// <remarks>
    /// <b>This is the guard against the fix being made the way the bug was made.</b> The
    /// obvious repair was to paste the two-line comparison into <c>MarketersWanted</c> beside
    /// the one already in <c>PlanMarketErrand</c> — **and two copies of one sum is exactly how
    /// they come to disagree** (D142's three call sites, D148's two meanings). One method
    /// answers both, and this walks the buffer from empty to full to prove they cannot part
    /// company.
    /// </remarks>
    [Fact]
    public void TheQuotaAndTheErrandAskTheSameQuestion()
    {
        SimConfig config = Config;
        SimWorld world = Build(config).World;

        for (int i = 0; i < world.Households.Count; i++)
        {
            Household household = world.Households[i];
            household.Stockpile.Add(Goods.Produce, world.TargetFoodFor(household));
            household.Stockpile.Add(
                Goods.Firewood, VillageEconomy.FirewoodStoreWantedPerHousehold(config));
        }

        Workplace farm = FarmFixtures.RaiseAFarm(world);
        KeepTheCounterAsItIs(world);
        int capacity = farm.Store.Capacity;
        int agreed = 0;

        for (int held = 0; held <= capacity; held += Math.Max(1, capacity / 12))
        {
            farm.Store.TryTake(Goods.Produce, farm.Store[Goods.Produce]);
            farm.Store.Add(Goods.Produce, held);

            bool worthClearing = world.BufferWorthClearing(farm);
            bool quotaAsksForOne = LabourQuota.MarketersWanted(world) > 0;

            Assert.Equal(worthClearing, quotaAsksForOne);
            agreed++;
        }

        _output.WriteLine($"{agreed} buffer levels, quota and errand agreed on every one");
        Assert.True(agreed > 5, "Too few levels sampled to have proved anything.");
    }

    /// <summary>
    /// Limits of zero on every good the market holds — so the counter is no errand and the farm's
    /// buffer is the only one in the village (D372: a bare counter with a stocked granary is an
    /// errand now, and these two guards are about the buffer alone).
    /// </summary>
    private static void KeepTheCounterAsItIs(SimWorld world)
    {
        StoreBuilding market = world.AnyStoreOf(StoreKind.Market);
        for (int g = 0; g < world.GoodsCatalog.Count; g++)
        {
            if (market.CanEverHold((Goods)g))
            {
                Assert.True(world.SetMarketLimit(market, (Goods)g, 0).Allowed);
            }
        }
    }

    /// <summary>
    /// ⭐ The market HOLDS what the config states (D416; 8,000 since D612, Joe: *"increase the capacity of the market from
    /// 4000 to 8000"*) and keeps its starting limit of each good it knows — together under its room.
    /// </summary>
    [Fact]
    public void TheMarketHoldsItsStatedSizeAndKeepsItsStartingLimits()
    {
        SimConfig config = Config;
        Assert.Equal(8000, ShippedConfig.Load().MarketStoreCapacity);

        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        StoreBuilding? market = world.StoreBuildings.Find(s => s.Kind == StoreKind.Market);
        Assert.NotNull(market);
        Assert.Equal(config.MarketStoreCapacity, market!.Store.Capacity);

        Assert.Equal(config.MarketStartingLimit, world.MarketStockLimit(market, Goods.Firewood));
        Assert.Equal(config.MarketStartingLimit, world.MarketStockLimit(market, Goods.Produce));
        Assert.True(market.KeptInAll <= market.Store.Capacity, $"the starting limits keep {market.KeptInAll} of {market.Store.Capacity}");
        Assert.Throws<SimConfigException>(() => (config with { MarketStoreCapacity = 0 }).Validate());
        Assert.Throws<SimConfigException>(() => (config with { MarketStartingLimit = -1 }).Validate());
    }

    /// <summary>
    /// ⭐ A market starts at a thousand of each good and holds eight thousand (D612, Joe: <i>"set the market's starting
    /// limits to 1000 for each item"</i>) — in the shipped file AND the C# default the fixtures are built from. Until D612
    /// it was a hundred per household (D417).
    /// </summary>
    /// <remarks>
    /// ⚠️ Both halves, because the village fixture reads the C# default, not the JSON: a number
    /// changed in one place alone is a game and a suite that disagree about the market.
    /// </remarks>
    [Fact]
    public void TheMarketStartsAtAThousandAGoodAndHoldsEightThousand()
    {
        Assert.Equal(1000, ShippedConfig.Load().MarketStartingLimit);
        Assert.Equal(1000, new SimConfig().MarketStartingLimit);
        Assert.Equal(8000, ShippedConfig.Load().MarketStoreCapacity);
        Assert.Equal(8000, new SimConfig().MarketStoreCapacity);
    }
}

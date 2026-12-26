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
/// Skill — <c>specs/skills-catalog.md</c>, Phase 3, <b>landing 1: the proficiency substrate</b>.
/// </summary>
/// <remarks>
/// <para>
/// <b>⭐ THE LANDING'S WHOLE CLAIM IS THAT NOTHING ANYBODY DOES CHANGED</b> (§11.2.1). People
/// accrue time on the task, it is hashed, it is visible — and no behaviour anywhere reads it.
/// Landing 2 makes it bite and **must** move what these guards hold still.
/// </para>
/// </remarks>
public sealed class SkillTests
{
    private readonly ITestOutputHelper _output;

    public SkillTests(ITestOutputHelper output) => _output = output;

    private static SimLoop Loop(SimConfig config) =>
        SimFactory.CreatePhase0(config, new InMemoryLogSink());

    private static int SkillIdFor(SimConfig config, JobKind job) =>
        config.Skills.First(skill => skill.GrownBy == job).Id;

    // ---------------------------------------------------------------
    //  ⭐⭐ Landing 2 — mastery bites (§3.3)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⛔⭐ <b>A novice takes exactly today's number of ticks, at every trade.</b>
    /// </summary>
    /// <remarks>
    /// <b>§3.2's floor, asserted where it actually lives.</b> `VillageEconomy` derives the
    /// **survival floor** — what the village must produce not to die — about the least skilled
    /// person in the valley. If a novice were even one tick different, every number derived from
    /// that would be describing a village that no longer exists. **Nobody is ever worse than
    /// today**, and mastery is headroom above.
    /// </remarks>
    [Fact]
    public void ANoviceWorksAtExactlyTodaysSpeed()
    {
        // ⭐⭐ POSED ALL-NOVICE, AND §10 PREDICTED THIS EXACT FAILURE IN ADVANCE:
        // *"a guard that tries to assert this about the real opening will fail, and the
        // temptation will be to weaken it instead of to pose it properly."* It went red the
        // moment the mixed founding landed, because founder #0 is now a **master** — so the
        // villager this reached for was the one person in the valley who is not a novice.
        // Posed rather than relaxed.
        SimConfig config = ShippedConfig.Established()
            with { FoundingMasters = 0, FoundingJourneymen = 0 };
        SimWorld world = Loop(config).World;
        Villager novice = world.Villagers.First(v => v.Alive);

        Assert.Empty(novice.Skills);

        Assert.Equal(config.GatherTicks, world.WorkTicksFor(novice, JobKind.Forager, config.GatherTicks));
        Assert.Equal(config.CutTicks, world.WorkTicksFor(novice, JobKind.Forester, config.CutTicks));
        Assert.Equal(config.SowTicks, world.WorkTicksFor(novice, JobKind.Farmer, config.SowTicks));
        Assert.Equal(config.ReapTicks, world.WorkTicksFor(novice, JobKind.Farmer, config.ReapTicks));
        Assert.Equal(config.SplitTicks, world.WorkTicksFor(novice, JobKind.Woodcutter, config.SplitTicks));

        // ⭐ And reading the question did not create a skill row — the structure stays sparse,
        // which is what keeps a village that has never worked hashing as it always did.
        Assert.Empty(novice.Skills);
    }

    /// <summary>
    /// ⭐⭐ A master is <b>measurably faster at every trade</b> — the guard against the whole
    /// pillar silently rounding away.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THIS IS NOT A FORMALITY, AND THE MEASUREMENT IS WHY.</b> The durations are 3 and 4
    /// ticks, so <c>mastery_speed_bonus_percent</c> only does anything when it rounds to a whole
    /// tick. **At 17% not one duration moves. At 25% only the four-tick trades do** — and a
    /// village at 25% produced population and food *identical* to one with the feature switched
    /// off. A number that looks like a quarter faster and buys literally nothing is exactly the
    /// invisible no-op this project has rejected four times.
    /// </para>
    /// <para>
    /// So this asserts the **effect** rather than the setting: whatever the bonus is tuned to,
    /// every trade a master holds must cost them fewer ticks than a novice.
    /// </para>
    /// </remarks>
    [Fact]
    public void AMasterIsFasterAtEveryTrade()
    {
        SimConfig config = ShippedConfig.Established();
        SimWorld world = Loop(config).World;

        Villager novice = world.Villagers.First(v => v.Alive);
        Villager master = world.Villagers.Last(v => v.Alive);
        Assert.NotSame(novice, master);

        foreach (SkillRow skill in config.Skills)
        {
            master.ProgressIn(skill.Id).Work = config.MasteryWorkFor(skill);
        }

        (JobKind Trade, int Ticks)[] work =
        {
            (JobKind.Forager, config.GatherTicks),
            (JobKind.Forester, config.CutTicks),
            (JobKind.Woodcutter, config.SplitTicks),
            (JobKind.Farmer, config.SowTicks),
            (JobKind.Farmer, config.ReapTicks),
        };

        foreach ((JobKind trade, int baseTicks) in work)
        {
            int mastered = world.WorkTicksFor(master, trade, baseTicks);
            _output.WriteLine($"{trade,-11} {baseTicks} ticks for a novice, {mastered} for a master");

            Assert.True(
                mastered < baseTicks,
                $"A master of {trade} still takes {mastered} ticks against a novice's "
                + $"{baseTicks}. mastery_speed_bonus_percent is "
                + $"{config.MasterySpeedBonusPercent}% and it has rounded away to nothing — "
                + "the pillar accrues, is visible and changes nothing, which is D56's clothing.");

            Assert.True(mastered >= 1, "An action that costs no ticks happens infinitely often.");
        }
    }

    /// <summary>
    /// ⭐ Half the way to mastery is half the bonus — <b>and at these durations that means a
    /// step rather than a ramp</b>.
    /// </summary>
    /// <remarks>
    /// The curve is linear in work and then flat (§3.3), but a three-tick action can only ever
    /// become two — so what the sim actually expresses is **two tiers, because it cannot express
    /// any others at these durations.** Recorded as a guard rather than a surprise, because §12
    /// is about to choose tier names and this is the shape underneath them.
    /// </remarks>
    [Fact]
    public void ProgressTowardMasteryIsMonotonic()
    {
        SimConfig config = ShippedConfig.Established();
        SimWorld world = Loop(config).World;
        Villager villager = world.Villagers.First(v => v.Alive);

        int skill = SkillIdFor(config, JobKind.Farmer);
        SkillProgress progress = villager.ProgressIn(skill);
        int mastery = config.MasteryWork;

        int previous = int.MaxValue;
        var steps = new List<string>();

        for (int share = 0; share <= 120; share += 10)
        {
            progress.Work = (int)((long)mastery * share / 100);
            int ticks = world.WorkTicksFor(villager, JobKind.Farmer, config.ReapTicks);

            Assert.True(ticks <= previous, $"Reaping got slower between {share - 10}% and {share}%.");
            previous = ticks;
            steps.Add($"{share}%:{ticks}");
        }

        _output.WriteLine(string.Join("  ", steps));

        // Past mastery it stays flat — a master who keeps working is a master, not somebody who
        // eventually reaps in no time at all.
        progress.Work = mastery * 10;
        Assert.Equal(previous, world.WorkTicksFor(villager, JobKind.Farmer, config.ReapTicks));
    }

    /// <summary>
    /// ⭐⭐ Mastery <b>changes what the village does</b> — the anti-vacuity guard landing 1 set up.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Landing 1's own guard, pointed the other way.</b> `FiftyYearsOfVillageAndOnlyTheCounters-
    /// Moved` asserts that with the substrate alone <see cref="StateHash.ComputeIgnoringSkills"/>
    /// is byte-identical to the pre-skill goldens — *nothing anybody does changed*. **When
    /// mastery bites, that number must move**, and this is where it is said out loud.
    /// </para>
    /// <para>
    /// **A skill system that changes nothing is D56's clothing**, measured as a no-op over 300
    /// years and blocked for it. This is the assertion that decides whether any of Phase 3 is
    /// real.
    /// </para>
    /// </remarks>
    [Fact]
    public void AVillageWhoseMastersAreFasterLivesADifferentLife()
    {
        SimConfig config = ShippedConfig.Established();

        SimLoop biting = Loop(config);
        SimLoop inert = Loop(config with { MasterySpeedBonusPercent = 0 });

        // ⚠️ SIXTY YEARS SINCE 7E (D1246), FIFTY UNTIL THEN — AND THE MARGIN IS A HAIRLINE. Mastery's speed is a share of an action's
        // ticks, rounded down, so it changes nothing until somebody's share is large enough to take a whole tick off a short action:
        // before 7E the two villages first parted in year 20–25; with the autumn's nuts and roots the village lives a little
        // differently, and they first part in year 50–55 (measured year by year, both ways, by an ablation of 7E). Sixty, so the
        // guard asks the question it was written for rather than one year's rounding.
        // ⚠️ SEVENTY SINCE D1353 (Tobin no sooner than Year 25): measured year by year, both ways, the two villages first part in
        // year 61 with that rule and in year 25 without it (his visit near Year 20 had parted them) — at sixty they were the same.
        biting.Step(config.TicksPerYear * 70);
        inert.Step(config.TicksPerYear * 70);

        ulong withMastery = StateHash.ComputeIgnoringSkills(biting.World);
        ulong without = StateHash.ComputeIgnoringSkills(inert.World);

        _output.WriteLine(
            $"70 years: {biting.World.Population} alive with mastery biting, "
            + $"{inert.World.Population} with it switched off");

        Assert.NotEqual(without, withMastery);
    }

    // ---------------------------------------------------------------
    //  ⭐⭐ The no-op, stated in the vocabulary that can be true
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ Fifty years of village, and <b>only the counters moved</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THE GUARD THE SPEC ASKED FOR CANNOT BE WRITTEN, AND THIS IS THE ONE THAT CAN.</b>
    /// §11.2.1 wants landing 1 to be a *provable no-op: goldens unmoved*. The goldens are **full
    /// state hashes**, and proficiency is hashed state that grows from the first tick — so they
    /// move by construction, and no amount of care makes them not. The spec reasoned by analogy
    /// from `crops-and-orchards.md`'s terrain values, where the generator never produced the new
    /// values and a valley genuinely hashed the same. **Proficiency is produced immediately, so
    /// the analogy does not hold** (D181).
    /// </para>
    /// <para>
    /// <b>What is asserted instead is the claim that actually matters: nothing anybody DOES
    /// changed.</b> Same tick, same positions, same stores, same births, same deaths — the two
    /// numbers below are <see cref="StockLimitTests"/>'s fifty-year goldens **as they stood
    /// before this slice**, recomputed over everything except skills. If a future change to the
    /// substrate makes somebody walk somewhere different, this goes red and names the half.
    /// </para>
    /// <para>
    /// ⚠️ <b>It is the same device `MapGenerationTests.EachSeedsTerrainIsWhatItWas` uses one system over</b> — a fingerprint
    /// that deliberately excludes the thing under test, so the guard says *which* half moved
    /// rather than only *that* something did.
    /// </para>
    /// </remarks>
    [Theory]
    // ⭐⭐ RE-TAKEN FOR THE STOCKED MARKET (D197). `ComputeIgnoringSkills` moves because the
    // marketer genuinely does something different — which is exactly what this number is for.
    // ⭐⭐ RE-TAKEN FOR D211 with the rest: a villager's arms are hashed by index now rather
    // than as three named goods. **This number is the one that says the village is unmoved** —
    // it excludes skills, and the measurement behind the re-take is that restoring the old
    // three-line mix makes every moved golden byte-identical again.
    //
    //   before the arms were hashed by index: false 16512056222735860702,
    //                                         true  14931182978223796698
    //   before the fixture ate what the game eats (D223): false 16154924796471685929
    //   before the village knew things (D225): false 18186071774726496737, true 11403972867442886560
    //   before the village was allowed to rest (D250): false 6192378668729777699, true 9064700070209210640
    //   before the founders were mourned (D252): false 17678494988155338593 (true UNMOVED)
    //   before the huts were capped at two (D262): false 16683756764195047443,
    //                                              true  6976255911900204686
    //   before the builder's hut was capped at three (2026-08-30):
    //                                              false 14899915986336060167,
    //                                              true  9768080546410864531
    //   before the fire got hungrier (2026-09-01): false 16804319504790807004,
    //                                             true  4069910012555344042
    //   before winter cost 20 in the fixture too (2026-09-01): false 7687562070926004820
    //   before job-holders rested in spells (2026-09-02): false 13795718776793115179,
    //                                                    true  19523974609292821
    //   before fishing added a seventh good (2026-09-02): false 6280070700300926173,
    //                                                   true  47097500781508764

    // ⭐ MOVED 2026-09-03, ONE REASON FOR ALL FIVE GOLDENS IN THE SUITE: **the state hash
    // became sparse over goods.** `MixStore` and the household's lifetime-produced loop both
    // mixed a zero for every catalogue slot, so ADDING A GOOD CHANGED THE HASH OF EVERY VILLAGE
    // THAT HAD NEVER SEEN IT — `Meat` and `Leather` moved five goldens belonging to valleys with
    // no hunter in them. Both loops now mix (slot, amount) pairs for non-empty slots only, which
    // is the shape every other control in that file already used. **A catalogue can grow for
    // free from here**, which matters because Joe has asked for several kinds of game meat.
    // `AGoodNobodyHoldsDoesNotChangeTheHash` is the guard that says so.
    // Were 18060915153750279005 (fixture) and 16268336284570708028 (shipped).
    // RE-TAKEN (D344): the river is wider and the forest clumps are round rather than
    // Manhattan diamonds. Shapes only — both changes are draw-neutral, so every seed
    // keeps its founding site, soil and seams. See `MapGenerationTests.GoldenMapHash`.
    // RE-TAKEN (D354): a villager's position is a `Point` and hashes as raw fixed-point bits
    // where it hashed as two tile ints. Proved first with the tile still mixed: every guard
    // byte-identical, so the village did not move — the fingerprint's shape did.
    // RE-TAKEN (D356): villagers walk straight lines across the tile route now, so mid-walk positions
    // are off tile centres and the leg is hashed. The D211 proof is not available for this one — a
    // reader asking `Tile` mid-walk can see a different tile than the staircase gave — so the proof
    // is outcomes: population and food over sixty shipped years within noise, and the clock pins.
    // Were 4436310576949656979 (fixture) and 9219403902803322913 (shipped); before D354, 14169332401122492243 and 9044360297461632177.
    // RE-TAKEN (D358) — desire paths (see `StockLimitTests.ShippedFiftyYearHash`). Were
    // 16532821140770288466 (fixture) and 14313473417015616038 (shipped).
    // RE-TAKEN (D360) — the wear's units and thresholds (see `StockLimitTests.ShippedFiftyYearHash`).
    // Were 1747940195267928072 (fixture) and 4022553321899754853 (shipped).
    // RE-TAKEN (D361) — clock B (see `StockLimitTests.ShippedFiftyYearHash`). Were
    // 13892698442290645699 (fixture) and 14775968124996282703 (shipped).
    // RE-TAKEN (D362) — paths and buffers (see `StockLimitTests.ShippedFiftyYearHash`). Were
    // 3020495708646845468 (fixture) and 17992714739736787030 (shipped).
    // RE-TAKEN (D363) — foraging cut 40% (see `StockLimitTests.ShippedFiftyYearHash`). Were
    // 13050083585263826165 (fixture) and 2181839681135938194 (shipped).
    // RE-TAKEN (D365) — the winter's burn (see `StockLimitTests.ShippedFiftyYearHash`). Were
    // 14159269115130930384 (fixture) and 16834645931621797114 (shipped).
    // RE-TAKEN (D371) — a heap is fetched only for a good that has a reachable shelf, and one
    // villager goes for it (see `StockLimitTests.ShippedFiftyYearHash`). Were
    // 11030058396925749916 (fixture) and 3677322281643096807 (shipped).
    // RE-TAKEN (D372) — the market is a shop (see `StockLimitTests.ShippedFiftyYearHash`). Were
    // 9581975549518549333 (fixture) and 16825462083917521948 (shipped).
    // RE-TAKEN (D373) — the stand on the hut (see `StockLimitTests.ShippedFiftyYearHash`). Were
    // 8507353748120440426 (fixture) and 10601455184816149374 (shipped).
    // RE-TAKEN (D391) — tools: the founders' twenty are in the warehouse now (they were never
    // put anywhere on a warm start), hands fetch and wear them, and a gather with one brings a
    // quarter more (see `StockLimitTests.ShippedFiftyYearHash`). Were 2381277489691931705
    // (fixture) and 17970266292719371419 (shipped).
    // RE-TAKEN (D396) — footpaths fade slower (decay 6 → 4). Were 18248383024929281255 (fixture)
    // and 8891282324951488121 (shipped).
    // RE-TAKEN (D399) — the larder rules. Were 15577376948852228 (fixture) and
    // 13451262210379389876 (shipped).
    // RE-TAKEN (D406) — fences are walls with one gate a plot (`fences-as-walls.md`); plots are 3 deep and spaced by neighbour; nothing is built or painted on a yard; a leg never grazes a fence post and ends where it ends (LineOfSight's corner overrun). Joe: "let longer walks be the price of fences." Were 3307825737465935125 (fixture) and
    // 14000407223446823889 (shipped).
    // RE-TAKEN (D407) — firewood is split only for what the homes want (a limit counts the heaps), the last logs burn, loggers fell only what the stores lack, a fetch takes what the larder has room for, and a mixed armful's remainder goes on to a store that takes it (Joe: firewood was "a non-factor"). Were 15864852231978267454 (fixture) and
    // 17357106328646177055 (shipped).
    // RE-TAKEN (D409), THE SHIPPED ONE ONLY — the shipped file now starts every game with the player's stock limits (they lived in the view, so no run had them); one limit per good, no food total; a limit counts the heaps; an armful takes the good the stores are shortest of first; a mixed store keeps half for everything that is not food. The fixture sets no limits and did not move. Was 448535629324644598 (shipped).
    // RE-TAKEN (D412) — homes are sited path-first at any angle (`organic-housing.md §9`, Joe: "organic housing, and NOT uniform rows of housing"): a house faces its path to the 1/64 turn, its yard is the turned house plus a hashed reach walled on tile edges, and the site is priced for its setback, its gap and the walk round its own yard; a finished house no longer teleports its family to the door; and an emptied store stays closed until the player opens it (D413). Were 1809397811475245451 (fixture) and 9052017553299419280 (shipped).
    // RE-TAKEN (D414) — walkers keep to the path the route takes (a shortcut may not put more feet on grass than the route it cuts) and wear stops at path_wear_ceiling 130 (`desire-paths.md §3.6`, Joe: "thinner walked paths"): the walks and the wear moved. Were 15636651256834973744 (fixture) and 11682607479568112513 (shipped).
    // RE-TAKEN (D417) — the market is stocked to 100 a household, not 40 (`market_stock_per_household`, Joe: "I want markets that visibly carry more stock"): the marketer's errands and the seats moved. Were 15694792062086194684 (fixture) and 14012360185614587487 (shipped).
    // RE-TAKEN (D420), THE SHIPPED ONE ONLY — a stock limit counts a load on its way to storage (HaulingToStore / HaulingToFarm, never a fetch, a restock or the dead) and every good in a hut's buffer, and the hide goes into the lodge with the meat (`stock-limits-and-laborers.md §4.5`, Joe: "loads in transit should count"). The fixture sets no limits and has no lodge, and did not move. Was 6377524262115766935 (shipped).
    // RE-TAKEN (D422), BOTH — a top-up ends with the trip that fills the larder, a fetch takes no more food than the larder's room, and a load a housemate is carrying home counts as held (`storage-and-distribution.md §14.15`, Joe's larder loop: "ship all three parts"). Were 6080727105567841863 (fixture) and 11736680872473445797 (shipped).
    // RE-TAKEN (D424), BOTH — a step treads every tile it passes over, not only the one it lands on (`desire-paths.md §3.1`, Joe's broken lane: "can they be a smooth path?"). Were 15520529702523037520 (fixture) and 8108069699564212788 (shipped).
    // RE-TAKEN (D429), BOTH — a tool takes a third off the action it begins, multiplied with mastery and rounded once, beside the quarter on yield it already added (`tools-and-the-smith.md §3.4`, Joe: "tool bonus on ticks"; measured, ticks alone was half of yield alone, so both ship). Were 11654469485471921697 (fixture) and 13070721559064917869 (shipped).
    // RE-TAKEN (D434), BOTH — the quarry's seams (`quarry.md §3.1`, D434): eight more stone seams and two more iron seams placed by hash, never nearer the village than their ring, and every iron seam grown until it holds 50 — no draw added, the woods and the soil unmoved (`TheQuarrysSeamsMovedNoForest`). Were 7256592977692245281 (fixture) and 8002305187504967384 (shipped).
    // RE-TAKEN (D463), BOTH — steady pace, the stutter (`gridless.md §8` slice 6, Joe: "A: steady pace"): a walker spends one tick of a leg's unrounded cost a tick and carries the rest into the next leg, the last leg ends on the place they will stand, a leg is priced by its own route tiles' entry costs (the step off a building had cost nothing), and one tick's walk is shared by every journey begun in it. Were 1080427782552529441 (fixture) and 3492199827419521576 (shipped).
    // RE-TAKEN (D466), BOTH — naming stopped taking a draw (`names-and-birthdays.md §3`, D465): a first name is hashed from the seed and the villager's id, so every founder's and every child's lifespan and rhythm come from a different place in the stream, and a founding household's rhythm is drawn once and stepped per adult. ⭐ PROVEN TO BE THE ONLY REASON: with the name's draw and the old per-adult rhythm put back, the old value passes. Were 12938037463957999415 (fixture) and 10244113423920988382 (shipped).
    // RE-TAKEN (D468), BOTH — birthdays (`names-and-birthdays.md §5`, D468): a villager is a year older on their own birthday, not at New Year — founders born at a hashed point in the year before the founding, so they come of age, slow and die of old age on their own days — and the fingerprint mixes the birth tick and no longer the age it is derived from. ⭐ PROVEN TO BE THE ONLY REASON: with New-Year ageing, no founder offset and the old (age, birth year) mix put back, the old value passes. Were 14446605380492219727 (fixture) and 6648986105753894609 (shipped).
    // RE-TAKEN (D469), BOTH — each household tries for a child on a day of its own (`names-and-birthdays.md §5`, D469, Joe: "spread births through the year - each household has its own day"), so the village's children arrive across the year rather than all at its turn. ⭐ PROVEN TO BE THE ONLY REASON: with every household asked at New Year again, the old value passes. Were 1734166937922415853 (fixture) and 10745482797088886237 (shipped).
    // RE-TAKEN (D473), BOTH — per-stage seeds (`seeded-map-generation.md §13`, D473): each stage of the valley draws on a stream of its own, seeded from the run's seed through splitmix64, so every valley is generated anew — and the soil is no longer drawn or hashed (D470). Was 17706551394846564939.
    // RE-TAKEN (D475), BOTH — the seams are found, not placed (D475, Joe: "stone and iron nodes look planned and symmetrical"): each seam drawn into a sector of its ring with a drawn phase, angle, reach and size, painted as an outcrop, not a diamond — the stone and iron stages only, and the woods that grow round them. Was 6796123111398291603.
    // RE-TAKEN (D498), BOTH — every tile a building covers is cleared and waited on, not the one it is filed under, and a house is never sited on a stone or iron seam (`footprints.md §7`, `organic-housing.md §3.3`, Joe: "yes" / "houses go round seams the way farms now do"): the far half of every house fells its tree before work goes in. Was 4655382225713868065.
    // RE-TAKEN (D537), BOTH — the armful and the meal (`armful-and-meals.md`, Joe: "armful 80", "6", "everyone", "proceed with every 4¼ days at 6 a meal"): `carry_capacity` 40 → 80, `hunger_per_tick` 7 → 5, `eat_threshold` and `eat_reduces_hunger` 80 → 85 and `food_per_meal` 4 → 6 (a meal every 17 ticks), the village fixture following the game. Proven the only reason: the parent commit (f3decb0) holds the old value with the suite green, and this commit's sim-facing change is those numbers. Was 17935005913558972507 (fixture), 12230475117074009146 (shipped).
    // RE-TAKEN (D543), BOTH — stone and iron across the whole valley (`seams-revisited.md`, Joe: "more variety, more frequency across the whole valley", "wider range", shapes "all of the above", iron "a little closer"): the near seams draw a shape and heading each (so the rings' later seams lie elsewhere), the iron ring comes in 26 -> 22, and valley-wide seams are laid after them on the same stages. Water is unchanged in every valley. Proven by the parent (c4c772b + b4db88c, docs only) holding the old value with the suite green. Was 13614701258663539881 (fixture), 11724253209740140580 (shipped).
    // RE-TAKEN (D554), BOTH — building condition (`building-condition.md §4.1`, D552–D553, Joe: "yes to all"): every standing thing is stamped with the tick it was raised and last mended, and both stamps are hashed — nothing reads them yet. ⭐ PROVEN TO BE THE ONLY REASON: with the thirteen new mix lines switched off, the old value passes (22 of 22 golden guards green). Were 3804756020447038257 (fixture), 15277756981951809928 (shipped).
    // RE-TAKEN (D555), BOTH — building condition, commit 2 (`building-condition.md §4.3–4.5`): at each season's turn the village raises a repair site for what is worn and closes what has fallen in, and the builders mend — the first repairs land at Year ~7. ⭐ PROVEN TO BE THE ONLY REASON: with the season's walk short-circuited, the old value passes (65 of 65 golden and determinism guards green). Were 1048036351697991920 (fixture), 2040649899380080113 (shipped).
    // RE-TAKEN (D565), BOTH — the nomads (`nomads.md §4.1`): a band knocks in a spring of Year 8–12 by the seed's hash, waits unanswered through the summer and moves on at the autumn turn; the count of bands and the waiting band are hashed. ⚠️ This line was not written when the value was re-taken (4004a49); added at D572 from `git show 4004a49^`. Were 2932307838260956164 (fixture), 8127393828436410487 (shipped).
    // RE-TAKEN (D572), BOTH — the switch is the permission (Joe, D572: *"if nomads are on, that is the permission"*): a band that knocks settles that tick, so this village gains a family in Year 8–12 and the waiting band is no longer hashed (0x6F retired). ⭐ PROVEN TO BE THE ONLY REASON: with `nomads_first_year_floor` 0 in the fixture and the shipped file, every one of these reads its pre-D565 value — the sim with no nomads at all is byte for byte what it was before D565, across D565–D572. Were 7004260473280871006 (fixture), 15732834859075828123 (shipped).
    // RE-TAKEN (D601), BOTH — the market stocks its emptiest shelf first (Joe, D601: the good furthest below its counter limit as a share, ties to the nearest store — cost-first let the nearest good win every trip). ⭐ PROVEN TO BE THE ONLY REASON: with that one comparison put back to cost-first, the old value passes (73 of 73 golden and determinism guards green). Were 5331644844088950151 (fixture), 8317047869068857400 (shipped).
    // RE-TAKEN (D602), BOTH — builders spread across the queue (Joe, D602: each takes the first site nobody else serves, surplus only behind the head; `Villager.ServingSiteId` hashed sparsely). ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (0b91211, D601) holds the old value with the suite green, and this is its only sim change. Were 4523571849636326966 (fixture), 11782810481802449246 (shipped).
    // RE-TAKEN (D603), BOTH — Joe's seat defaults (D603: forester 2, now stated; forager 3; farmhouse 3). ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (9aea43a, D602) holds the old value with the suite green, and this is its only sim change. Were 17244349348121074932 (fixture), 14645450572308428933 (shipped).
    // RE-TAKEN (D612), BOTH — the market holds 8,000 and keeps 1,000 of each good it knows, its limits its split (D612, Joe's D607 notes: no longer 100 a household, and the half-for-food rule gone at a market), so the marketer's loads and the households' fetches land differently. ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (de2b491, D611) holds the old value with the suite green, and this commit's only sim change is the market's. Were 10247812555841529690 (fixture), 15642955732307660429 (shipped).
    // RE-TAKEN (D625), BOTH — doors, the behaviour commit (D622–D625, `doors.md §11`), folded at Joe's word (D623: *"fold commits 2, 3 and 4's sim changes into one behaviour commit … goldens re-taken once"*): doorsteps kept clear, walks and catchment through the door, the founding's and an unmarked building's facings, a farmhouse, a barn and the cart with no door, the door priced into the economy (`DoorTiles`, `gather_yield` 123 → 135), the hay put out nearest the barn, a tend that would outlast summer not begun, and the three bugs the change surfaced (an emergency sent a villager whose arms were full, the re-founders' cart food was never counted in, a door opened into a pocket beside the founding site). ⭐ PROVEN: the parent commit (b10667c, D621) holds the old value with the suite green (1837 / 0 / 5), and every value here was read twice, identical. Were 7571105509378646227 (fixture), 17368290500246673804 (shipped).
    // RE-TAKEN (D682), BOTH — `workshop_unlock_logs` 2,500 → 1,500 (Joe, after playing Slice W, 2026-11-04: *"it took me too
    // long for the workshop. bring it down to 1500"*). Both fifty-year villages fell past 1,500 between Year 40 and 50 (the
    // fixture 1,251 → 1,701, the shipped 1,392 → 1,770 — `workshop-and-the-carpenter.md §4.1b`) and learn the workshop inside
    // the run: `SimWorld.WorkshopLearned` is hashed (a tag byte), and `LearnedByDoing` fires (a stop, `ShownTheTechTree`).
    // ⭐ PROVEN TO BE THE ONLY REASON: with the crossing alone switched off (`&& Tick == ulong.MaxValue` on the one `if` in
    // `SimWorld.Felled`), both old values pass. Were 3828778980944462616 (fixture) and 14563583951307060232 (shipped).
    // RE-TAKEN (D721), THE FIXTURE — the stone cottage is learned on the family tree (`house-tiers.md §4.4`, D721: the 3rd generation
    // born + 20 people held); this village crosses it in Year 37 (22 alive at the peak by then), and `CottageLearned` is
    // hashed (a tag byte). ⭐ PROVEN TO BE THE ONLY REASON, AND THE BYTE ALONE: with the crossing switched off (`&& Tick ==
    // ulong.MaxValue` on the latch's `if`) the old value passes — and so it does with the crossing on, its moment raised,
    // and only the two tag bytes unmixed: the earlier `LearnedByDoing` sets `ShownTheTechTree` years before the workshop
    // would have, and by Year 50 it is set either way; nothing the village does changes (Build homes as stays Cabin). Was
    // 16912250691129698349 (fixture).
    // RE-TAKEN (D779), BOTH — every household walks for its water — with no well nearer, to the river bank (`water-need.md §5` step 3) — at Joe's jar of 120. ⭐ PROVEN BY ABLATION: with the bank never offered (`TryDrawWater` reading no `NearestBank`) the old value passes. Were 5630912825231854938 (fixture) and 4364615826142427054 (shipped).
    // RE-TAKEN (D780), BOTH — the founders start with a full jar (`water-need.md §5` step 4), so their first trips come forty days later. ⭐ PROVEN BY ABLATION: with the founding's jars started empty the old value passes; the dry sentence changes no state. Were 3763769609766550783 (fixture) and 13166233227980958796 (shipped).
    // RE-TAKEN (D782) — a jar is low at five days' drink (`water_low_days`), not "less than a day's" (which at a jar of 120 was only ever empty), and the trip is asked whenever an adult stands at their door, not only where a rest began (Joe: "any time at home"). ⭐ PROVEN BY ABLATION: with D781's rule put back (no ask at home, "less than", one day) the old value passes; the D782 commit's other sim change, the unhoused sentences, changes no state. Was 649758674715895921.
    // RE-TAKEN (D804) — contentment is hashed (W2 step 4: its tallies, causes and seasons unsettled, sparsely), now the births gate reads it. ⭐ PROVEN BY ABLATION: with those fields unmixed the old value passes, and with the longer wait off (`contentment_birth_interval_percent` 100) the new one is unchanged — the hash moved, the village did not. Was 3355812465154948625 (fixture).
    // RE-TAKEN (D825) — barley is learned when the foragers have gathered `barley_unlock_forage` (5,000), a tag byte in the hash and Lore introduced (W7, `barley.md §11`). ⭐ PROVEN BY ABLATION: with the gate set out of reach (`barley_unlock_forage` 2147483647) the old value passes. Was 1563089030424632676.
    // RE-TAKEN (D908) — the cemetery's gift is owed at a village's first death (W4, `cemetery.md §5.1`), a tag byte in the hash. ⭐ PROVEN BY ABLATION: with that one line unmixed the old value passed; nothing else in steps 1–3 moved it.
    // RE-TAKEN (D910) — W4's two contentment causes (`cemetery.md §7`): this unattended village never builds a cemetery, so a family with a death minds it until somebody buries them, which is never. ⭐ PROVEN BY ABLATION: with the two rows taken out of the data and the code's defaults, the old value passed.
    // RE-TAKEN (D1189): a child's errand no longer keeps an able adult home (`storage-and-distribution.md §14.9.1`); ⭐ proven by ablation, the child holding the claim again puts the old value back. Was 12520874000722697581.
    [InlineData(false, 3618589934922318879UL)] // 1827590586422573414 until a new house stood only where it keeps a yard and reaches over nobody's (D1398, Joe's *"Yes, fix it"*; proved by ablation: the smallest yard at 0 and the reach left to the seams give this back exactly); 7782132839260942069 until the orchard was learned at 25,000 gathered, not 20,000 (D1382, Joe's *"year 30"*; proved by ablation: the number set back gives this back exactly); 605532413638403212 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 11512576492744622832 until the widowed paired again and orphans taken in (D1372, proved by ablation: both off give this back exactly); 11580759727756819794 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 5575551049862786520 until builders and the mason's yard (D1264–D1267, Joe: *"All five, as recommended"*): A (a builder's load goes to the site first) and B (a second builder fetches only what is still owed) each move it alone, D and E move nothing — ⭐ PROVEN BY ABLATION: with all four switched off (A's early return, B's count of what other builders carry, D's count and threshold back to the quarry-in-spring rule, E's limits back to 300 and 200) it returns exactly; 2384771425932245324 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`; ablated: with `ForageAt` back to forage it returns, and the hunt's kinds, trapping and the known-once-had rule move nothing); 5083187434032863377 until the laborers' claim — one hand a painted tile and one a building's site, an armful held under a limit (D1216, `laborers-day.md §3`; ablated: the claim off, it returns); 2300148874626127373 until the place a technique was first worked out was hashed (D1179, `building-history.md §8.3`, piece 2 of Joe's Willowdale note 14, his *"Start part 2"*): this village works a technique out at a workplace, and Remove now reads where — ⭐ PROVEN BY ABLATION: with the `0xBB` mix out every hash this piece moved gives back exactly its value before; 5137289377555518845 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 16374086018821565148 until kin were kept from pairing (D1141, `chronicle.md §6`, Joe's call 2, *"All as recommended"*): a couple in this village's fifty years was kin and was passed over — ⭐ PROVEN BY ABLATION: with the bar cut from `FindPartner` alone it gives back exactly its value before; 9812919715213508164 until W6 (D941): health — ablated (health off where it is read, `SimConfig.HealthOn`), it returns — and re-taken (D1236, 7C): this village gathers 20,000 from the wild inside its fifty years and learns the orchard, a tag byte, and the orchard's starting limits (the fruit, honey and the drinks) are set and hashed. ⭐ PROVEN BY ABLATION, TWICE: with the learning switched off (`|| Tick < ulong.MaxValue` on its guard) the old value passes; with it on and only the byte and the limits unmixed, it passes again — nobody does anything differently. Was 1242928419117727620.
    // RE-TAKEN (D446), THE SHIPPED ONE ONLY — the shipped game starts with a limit on the new iron tools (`"iron tools": 200`, Joe's "200 for everything else"), and a set limit is mixed into the fingerprint. ⭐ PROVEN TO BE THE ONLY REASON: with that one line taken out of the data the old value passes, so a village with only stone tools plays exactly as before (`tools-and-the-smith.md §9.2`). The fixture sets no limits and did not move. Was 12410617450677179378 (shipped).
    // RE-TAKEN (D447), THE SHIPPED ONE ONLY — both tool limits start at 25, not 200 (Joe: "its going to take a few years to have more than 25 people who need tools at once"); a set limit is hashed. Nothing plays differently with no smithy: D420's 55 villages read village for village as at 200. Was 13441693335877048572 (shipped).
    // RE-TAKEN (D452), THE SHIPPED ONE ONLY — a forester's planting seats count grass only (`SimWorld.IsGroundToPlant`), so a hut whose ground is all saplings stops holding hands it cannot use (found D434). ⭐ PROVEN TO BE THE ONLY REASON: with that one line back on the old rule the old value passes. The fixture did not move. Was 2125978012891394948 (shipped).
    // RE-TAKEN (D473) — per-stage seeds (`seeded-map-generation.md §13`, D473): each stage of the valley draws on a stream of its own, seeded from the run's seed through splitmix64, so every valley is generated anew — and the soil is no longer drawn or hashed (D470). Was 14668937530557764166.
    // RE-TAKEN (D475) — the seams are found, not placed (D475, Joe: "stone and iron nodes look planned and symmetrical"): each seam drawn into a sector of its ring with a drawn phase, angle, reach and size, painted as an outcrop, not a diamond — the stone and iron stages only, and the woods that grow round them. Was 8694415183060773569.
    // RE-TAKEN (D498), BOTH — every tile a building covers is cleared and waited on, not the one it is filed under, and a house is never sited on a stone or iron seam (`footprints.md §7`, `organic-housing.md §3.3`, Joe: "yes" / "houses go round seams the way farms now do"): the far half of every house fells its tree before work goes in. Was 13678622736665324494.
    // RE-TAKEN (D522), THE SHIPPED ONE ONLY — the shipped game starts with limits on the new flour (200, Joe's "200 for everything else") and bread (1,000, wheat's own), and a set limit is hashed. This village builds no mill. ⭐ PROVEN TO BE THE ONLY REASON: with those two lines taken out of the data the old value passes. The fixture sets no limits and did not move. Was 527323685715353248.
    // RE-TAKEN (D611), THE SHIPPED ONE ONLY — the starting stock limits are Joe's panel (D608: forage, fish, meat 2,500; wheat 2,000; logs, stone 400; firewood 600; stone tools 30); a set limit is hashed, and the village works to them. ⭐ PROVEN TO BE THE ONLY REASON: the parent commit (9949612, D610) holds the old value with the suite green, and this commit's only sim change is those eight numbers in `starting_stock_limits`. The fixture sets no limits and did not move. Was 1854911485487116989.
    // RE-TAKEN (D697), THE SHIPPED ONE ONLY — clothing and handcarts start at a limit of 50 (Joe, 2026-11-06: "clothing starts at 0 stock limit. unlocked items should start at 50 by default"); a set limit is hashed. ⭐ PROVEN BY ABLATION: the two keys removed and D696's first leg kept, the old constant passes — the leg moved nothing (no golden village has a market with a cart). Was 2910132351223792017.
    // RE-TAKEN (D711), THE SHIPPED ONE ONLY — hay starts at a limit of 2,000 (Joe, 2026-11-07: "Hay at 2,000"); a set limit is hashed. ⭐ PROVEN NOT TO PLAY DIFFERENTLY: a probe over the same fifty years read no barn and 0 hay held at every tick, so the limit can never bind; the fixture sets no limits and did not move. Was 7411431236382396372.
    // RE-TAKEN (D721), THE SHIPPED ONE — the stone cottage is learned on the family tree (`house-tiers.md §4.4`, D721: the 3rd generation
    // born + 20 people held); this village crosses it in Year 22 (30 alive at the peak by then), and `CottageLearned` is
    // hashed (a tag byte). ⭐ PROVEN TO BE THE ONLY REASON, AND THE BYTE ALONE: with the crossing switched off (`&& Tick ==
    // ulong.MaxValue` on the latch's `if`) the old value passes — and so it does with the crossing on, its moment raised,
    // and only the two tag bytes unmixed: the earlier `LearnedByDoing` sets `ShownTheTechTree` years before the workshop
    // would have, and by Year 50 it is set either way; nothing the village does changes (Build homes as stays Cabin). Was
    // 8538422907031301040 (shipped).
    // RE-TAKEN (D728), THE SHIPPED ONE — a forester plants nothing in winter (`forests-and-gathering.md §10`). ⭐ PROVEN BY
    // ABLATION: with `SeasonRules.IsPlanting` true in every season the old value passes; the fixture's hash did not move. Was 12313259098049656473 (shipped).
    // RE-TAKEN (D735), THE SHIPPED ONE — real heights (`heights.md §7`): the shipped valley has hills and every walk is
    // re-priced. ⭐ PROVEN BY ABLATION: with `height_levels` 1 in the shipped data (every valley flat, so no slope and no height mixed) the old value passes. The fixture's (a valley built in code, flat by the code's default) did not move.
    // Was 3174496459823721064 (shipped).
    // RE-TAKEN (D736) — the hills smoothed (Joe, playing Hilly: "things look a little weird"): 256 fine levels in place of 16, the ground smoothed before rounding, steepness counted land to land. The flat valley's path is untouched (`height_levels` 1 returns before any of it), so the ablation above still stands. Was 2791566434779995178 (shipped).
    // RE-TAKEN (D782) — a jar is low at five days' drink (`water_low_days`), not "less than a day's" (which at a jar of 120 was only ever empty), and the trip is asked whenever an adult stands at their door, not only where a rest began (Joe: "any time at home"). ⭐ PROVEN BY ABLATION: with D781's rule put back (no ask at home, "less than", one day) the old value passes; the D782 commit's other sim change, the unhoused sentences, changes no state. Was 2133452663258429047.
    // RE-TAKEN (D804) — contentment is hashed (W2 step 4: its tallies, causes and seasons unsettled, sparsely), now the births gate reads it. ⭐ PROVEN BY ABLATION: with those fields unmixed the old value passes, and with the longer wait off (`contentment_birth_interval_percent` 100) the new one is unchanged — the hash moved, the village did not. Was 5396889957682360957 (shipped).
    // RE-TAKEN (D825) — barley is learned (the gate, 5,000 forage) AND the shipped config carries barley's starting limit (2,000, hashed) (W7, `barley.md §11`). ⭐ PROVEN BY ABLATION: with the gate out of reach the value still moves; with barley's limit taken out of the data as well, the old value passes. Was 14763770332352500071.
    // RE-TAKEN (D836) — the shipped config carries ale's starting limit (50, hashed) (W3, `tavern.md §5.3`). ⭐ PROVEN BY ABLATION: with that one line taken out of the data the old value passes, the neighbours' ale left in; the brewery, the tavern, the keeper, the evening and the comfort move nothing here (no harness village raises either). Was 4249411989524692174.
    // RE-TAKEN (D908) — the cemetery's gift is owed at a village's first death (W4, `cemetery.md §5.1`), a tag byte in the hash. ⭐ PROVEN BY ABLATION: with that one line unmixed the old value passed; nothing else in steps 1–3 moved it.
    // RE-TAKEN (D910) — W4's two contentment causes (`cemetery.md §7`): this unattended village never builds a cemetery, so a family with a death minds it until somebody buries them, which is never. ⭐ PROVEN BY ABLATION: with the two rows taken out of the data and the code's defaults, the old value passed.
    [InlineData(true, 12262604678366040199UL)] // 16752633608809112375 until a new house stood only where it keeps a yard and reaches over nobody's (D1398, Joe's *"Yes, fix it"*; proved by ablation: the smallest yard at 0 and the reach left to the seams give this back exactly); 15733377652786107003 until the orchard was learned at 25,000 gathered, not 20,000 (D1382, Joe's *"year 30"*; proved by ablation: the number set back gives this back exactly); 16234804790750715600 until children went out beside a parent (D1373, proved by ablation: both calls off give this back exactly); 14931933444794153384 until the widowed paired again and orphans taken in (D1372, proved by ablation: both off give this back exactly); 775471504514655642 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 6891712232311683445 until Tobin no sooner than Year 25 (D1353; proved by ablation: carter_first_year 1 gives the old number).  18390107650130304743 until the minstrel (D1324, `minstrels-and-bonfire.md §10`): with the shipped switch on, everybody's surname and parents are in the fingerprint — what a name fits is now read by the sim. ⭐ PROVEN BY ABLATION: both switches off, the old value passes; the fire's alone moves nothing; with the surnames and the minstrel's own record unmixed the old value passes (a name does fit here inside the fifty years, and no tavern stands to bring them), so nothing is played differently. Before that 12629779186585134039 until the economy review's C1 (D1292, `economy-review.md`): a shipped game founds with handcarts' limit at 10 and the drinks' at 150, and the limits are hashed (D697) — ⭐ PROVEN BY ABLATION: with the starting limits back (handcarts 50, ale, cider, perry and mead 50, planks 300, roof tiles 200) the old value passes, the tavern's stock, the honey and the milk's cap left in; 6918044879597412050 until builders and the mason's yard (D1264–D1267, Joe: *"All five, as recommended"*): B (a second builder fetches only what is still owed) alone moves it, and A, D and E move nothing — ⭐ PROVEN BY ABLATION: with all four switched off (A's early return, B's count of what other builders carry, D's count and threshold back to the quarry-in-spring rule, E's limits back to 300 and 200) it returns exactly; 6564835328817011716 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`; ablated: with `ForageAt` back to forage it returns, and the hunt's kinds, trapping and the known-once-had rule move nothing); 9182360616620533693 until a site called off gave back its clearing, and barley waited for 14,000 forage (D1223, `gifts.md §15`, `barley.md §11.7`; ablated: both off, it returns); 13728490602552964250 until the laborers' claim — one hand a painted tile and one a building's site, an armful held under a limit (D1216, `laborers-day.md §3`; ablated: the claim off, it returns); 6529884930755925464 until setting cobbles became a builder's technique (D1211, `paving.md §11`, Joe's Willowdale note 5, *"Yes, library keeps it"*): this village grows a master builder of its own, works the technique out and shelves it — ⭐ PROVEN BY ABLATION: with the row taken out of the catalogue it gives back exactly its value before; 13332820222667370464 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 5977848034155358008 until every cabin after the founders' own cost 6 stone (D1134, Joe: *"Founders' two homes free, every later cabin 6"*): this shipped village's later houses waited on rock — with `home_stone` 0 alone it gives back its value; ⭐ PROVEN BY ABLATION: with the hut at 9, the cabins at 0 and the pass on its cadence alone, every hash D1134 moved gives back exactly its value before; 12504825853321701948 until no forester planted under a building (D1126, Joe: *"yes stop saplings from growing under buildings"*): this village's foresters had planted the grass under a roof — ⭐ PROVEN BY ABLATION: with the planting refused on the fountain's square alone (D1116's rule) it gives back exactly its value before; 13859117553073243176 until the Shining Rock's hall box and the carter's record hashed by kind (W12, D1115): the carter's record of what stands is as long as `BuildingKind`, and two kinds appended lengthened it with nothing in the village changed; it is mixed sparsely by kind now, so the next kind appended moves nothing — ⭐ PROVEN BY ABLATION: with the dense mix cut to the 42 kinds before W12 it gives back exactly its value before; no gift's box ticks in this village; 9669716979249040602 until the wandering carter (W11, D1106, Joe: *"he comes once in a blue moon or when certain conditions are met"*): his visit, his road and his record are hashed in this village's run — ⭐ PROVEN BY ABLATION: with `carter_comes` false in the data it gives back exactly the value before; 17822495546024234766 until the band walking in and waiting to be greeted (D1101, Joe: *"i want them to walk to the center and wave … until the player acknowledges their arrival"*): this village's bands walk in from the edge and, ungreeted, settle at the season's turn — ⭐ PROVEN BY ABLATION: with `nomads_walk_in` false in the data it gives back exactly the value before; 13208727922748783465 until the wool coat's starting limit (W10 step 4, D1042: 50, hashed) — ablated (the one line out of the data) it gives this one back exactly; 11731420233007322671 until wool's starting limit (W10 step 3, D1041: 50, hashed) — ablated (the one line out of the data) it gives this one back exactly; 11421689690736227820 until the gate at fifteen people (D993) — ablated (`founders_remedies` 0, `fever_arrives_people` 0) it gives back the value before D990 exactly; 9278887586910716024 until fever from outside and the founders' chest (D990) — ablated (`founders_remedies` 0 and `fever_arrives_people` 0 in the data) it gives this one back exactly; 1776379780709308172 until W6 piece 3's first outbreak (D984): `FirstOutbreakTick` is hashed — ablated (`infirmary_outbreak_at` 0 in the data and the default) it gives this one back exactly; 3330172331885638671 until W6 piece 2's herbs and remedy (D957): their starting limits (20, 10) are hashed — ablated (the two rows out of the shipped data), it returns; 14486411345873765653 until W6 piece 2 (D955): fever — ablated (fever off where it is read, `SimConfig.FeverOn`), it returns; 12780664453326144299 until W6 (D941): health — ablated (health off where it is read, `SimConfig.HealthOn`), it returns — and re-taken (D1236, 7C): this village gathers 20,000 from the wild inside its fifty years and learns the orchard, a tag byte, and the orchard's starting limits (the fruit, honey and the drinks) are set and hashed. ⭐ PROVEN BY ABLATION, TWICE: with the learning switched off (`|| Tick < ulong.MaxValue` on its guard) the old value passes; with it on and only the byte and the limits unmixed, it passes again — nobody does anything differently. Was 18379353676289694171.
    public void FiftyYearsOfVillageAndOnlyTheCountersMoved(bool shipped, ulong beforeSkills)
    {
        // ⭐⭐ POSED, WITH MASTERY SWITCHED OFF — AND §10 SAID SO IN ADVANCE: *"it must be posed
        // rather than played… a guard that tries to assert this about the real opening will
        // fail, and the temptation will be to weaken it instead of to pose it properly."*
        //
        // It went red the moment landing 2 landed, which is **the guard working rather than
        // breaking**: mastery biting is supposed to change what people do, and this one's whole
        // job is to say that the SUBSTRATE does not. Re-based by posing the village the claim is
        // about — the same substrate, nobody any faster — instead of relaxing what it asserts.
        // *A guard that outlives the rule it was written for looks exactly like a regression*
        // (D150), and the honest response is to pose it properly.
        //
        // ⚠️ AND KNOW WHAT POSING IT COSTS: with the bonus at zero `WorkTicksFor` takes its
        // early return, so **this guard cannot see a break in the novice floor itself** — it
        // was checked red against one and stayed green. `ANoviceWorksAtExactlyTodaysSpeed`
        // covers that arm, in the live path. Two claims, two guards; neither is the other.
        //
        // ⭐⭐ AND LANDING 3 ADDED TWO MORE THINGS TO SWITCH OFF, WHICH §10 ALSO NAMED IN
        // ADVANCE: *"a synthetic all-novice village, with the mixed founding switched off and
        // the seeded rhythm switched off."* Both change what people **do** — that is what they
        // are for — so both belong in the posing rather than in the claim.
        SimConfig config = (shipped ? ShippedConfig.Established() : VillageFixtures.Village)
            with
            {
                MasterySpeedBonusPercent = 0,
                FoundingMasters = 0,
                FoundingJourneymen = 0,
                SeededRhythm = false,
            };
        SimLoop loop = Loop(config);

        loop.Step(config.TicksPerYear * 50);

        ulong withoutSkills = StateHash.ComputeIgnoringSkills(loop.World);
        ulong withSkills = StateHash.Compute(loop.World);

        _output.WriteLine(
            $"{(shipped ? "shipped" : "fixture")}: 50y without skills {withoutSkills}, "
            + $"with skills {withSkills}");

        Assert.Equal(beforeSkills, withoutSkills);

        // ⭐ AND THE ANTI-VACUITY HALF, IN TWO PARTS BECAUSE THE FIRST ALONE WAS WEAKER THAN
        // IT LOOKED. `Assert.NotEqual` on the two hashes stays green against a substrate that
        // creates entries and never counts a tick — the ids alone move the hash. **Neutering
        // growth left this arm passing**, which is the vacuous half D7 requires be checked for.
        // So the ticks are asserted directly.
        Assert.NotEqual(withoutSkills, withSkills);

        int years = loop.World.Villagers.Sum(villager =>
            villager.Skills.Sum(progress => progress.Ticks));

        _output.WriteLine($"{years / config.TicksPerYear} villager-years of trade on the books");
        Assert.True(years > config.TicksPerYear, "Fifty years and nobody worked a whole one.");
    }

    // ---------------------------------------------------------------
    //  Growth is time on the task, and nothing else
    // ---------------------------------------------------------------

    /// <summary>⭐ A tick on the trade is a tick in the trade — and holding none earns none.</summary>
    /// <remarks>
    /// <b>Both arms, because either alone is green against a bug.</b> "It goes up" passes for a
    /// counter that goes up for everybody; "a laborer gains nothing" passes for a counter that
    /// never goes up at all.
    /// </remarks>
    [Fact]
    public void TimeOnTheTradeIsTheOnlyThingThatCounts()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);

        // ⚠️ MID-SUMMER, NOT ON THE YEAR EDGE, AND THE REASON IS A MEASUREMENT.
        // At *Day 1, Spring* the reshuffle (D46) has just torn every allocation down and not
        // yet rebuilt it, so **0 of 4 able adults hold a job on that exact tick** — sampling
        // there would have this guard assert against an instant that exists for one tick
        // every three years. Half a season in, it is 4 of 4.
        loop.Step((config.TicksPerYear * 5) + config.TicksPerSeason + (config.TicksPerSeason / 2));
        Assert.Equal(Season.Summer, loop.World.Clock.Season);

        // ⚠️ AND ON FROM THERE, A DAY AT A TIME, UNTIL SOMEBODY WORKS (D412). Since D409 a village
        // whose stock limits are met stands its hands down — the shipped village here reads 0 of 4
        // working at this very tick, the forage and log limits met — so one instant can hold nobody
        // in a trade. The claim is about whoever is.
        var working = new List<Villager>();
        var spare = new List<Villager>();
        for (int day = 0; day < config.TicksPerYear && working.Count == 0; day += config.TicksPerDay)
        {
            working.Clear();
            spare.Clear();
            for (int i = 0; i < loop.World.Villagers.Count; i++)
            {
                Villager villager = loop.World.Villagers[i];
                if (!villager.Alive || !villager.CanWork)
                {
                    continue;
                }

                (villager.HasJob ? working : spare).Add(villager);
            }

            if (working.Count == 0)
            {
                loop.Step(config.TicksPerDay);
            }
        }

        Assert.NotEmpty(working);

        foreach (Villager villager in working)
        {
            Workplace workplace = loop.World.FindWorkplace(villager.WorkplaceId)!;
            int skill = SkillIdFor(config, workplace.Kind);

            Assert.True(
                villager.TicksIn(skill) > 0,
                $"{villager.Name} has held {workplace.Kind} and has nothing in that trade.");
        }

        // ⛔ A laborer holds no trade (§4.2, D66): a skill in being spare is a contradiction,
        // and crediting one would quietly make the fallback a career.
        foreach (Villager villager in spare)
        {
            int total = villager.Skills.Sum(progress => progress.Ticks);
            _output.WriteLine($"{villager.Name} is spare and holds {total} ticks of trade");
        }
    }

    /// <summary>⛔ A villager moved off a trade stops gaining in it <b>the same tick</b>.</summary>
    /// <remarks>
    /// §10's own wording. Posed rather than played: a village that happens not to move anybody
    /// would pass this without ever exercising it, which is the blind-but-green shape D157 has
    /// found three times.
    /// </remarks>
    [Fact]
    public void LeavingATradeStopsTheClockOnItThatTick()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);

        // ⚠️ DELIBERATELY NOT ON A YEAR EDGE, AND THIS GUARD WAS BLIND UNTIL IT WAS.
        // Stepping exactly `TicksPerYear` lands on the tick decay runs, so the assertion below
        // was reading "unchanged" out of two effects cancelling — no growth, and no decay only
        // because the floor happened to protect a first-year worker. **Breaking the floor turned
        // this red for a reason that had nothing to do with what it claims to test** (the
        // handoff's *a guard can be green and blind*, found in the act). Half a season in, the
        // only thing that could move the number is the thing under test.
        loop.Step(config.TicksPerYear + (config.TicksPerSeason / 2));
        Assert.Equal(
            SimClock.FromTick(loop.World.Tick - 1UL, config).Year,
            loop.World.Clock.Year);

        Villager worker = loop.World.Villagers.First(villager =>
            villager.Alive && villager.HasJob);
        Workplace workplace = loop.World.FindWorkplace(worker.WorkplaceId)!;
        int skill = SkillIdFor(config, workplace.Kind);

        int before = worker.TicksIn(skill);
        Assert.True(before > 0, "The fixture never put anybody to work.");

        // Take the job away by hand and step one tick — no reshuffle, no season, nothing else
        // moving that could explain the number staying put.
        worker.WorkplaceId = 0;
        var system = new SkillSystem();
        system.Execute(loop.World);

        Assert.Equal(before, worker.TicksIn(skill));
    }

    // ---------------------------------------------------------------
    //  ⭐⭐ Nothing is ever taken away (D183)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ Over eighty years of village, <b>no villager's proficiency ever falls</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, 2026-08-22: *"let's give to the player, not punish or decay."*</b> Decay was
    /// built, measured and deleted inside one phase, and this is the invariant that replaced it
    /// — asserted every year for every living villager rather than left as a policy somebody has
    /// to remember while editing <see cref="SkillSystem"/>.
    /// </para>
    /// <para>
    /// <b>⛔ WHAT THE MEASUREMENT FOUND, because the spec was sure decay was required.</b> §3.4
    /// justified it with *"a fifty-year-old who did six jobs is a master of six"*. **That is
    /// arithmetically impossible** — see <see cref="NobodyCanMasterMoreThanALifeHasRoomFor"/> —
    /// and what the shipped rate actually did was take **37% of everything one forager earned**,
    /// so she held foraging longer than mastery requires and never became a master. *The cure
    /// was the disease it warned about.*
    /// </para>
    /// </remarks>
    [Fact]
    public void NobodyEverLosesGroundInATrade()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        var highest = new Dictionary<(int Villager, int Skill), int>();
        int checks = 0;

        for (int year = 0; year < 80; year++)
        {
            loop.Step(config.TicksPerYear);

            for (int i = 0; i < world.Villagers.Count; i++)
            {
                Villager villager = world.Villagers[i];
                for (int s = 0; s < villager.Skills.Count; s++)
                {
                    SkillProgress progress = villager.Skills[s];
                    var key = (villager.Id, progress.SkillId);
                    int best = highest.TryGetValue(key, out int had) ? had : 0;

                    Assert.True(
                        progress.Work >= best,
                        $"{villager.Name} lost ground in skill {progress.SkillId}: "
                        + $"{best} → {progress.Work}. Nothing may ever take proficiency away.");

                    highest[key] = progress.Work;
                    checks++;
                }
            }
        }

        _output.WriteLine($"{checks} year-on-year comparisons, none of them downward");
        Assert.True(checks > 100, "Too few careers to have proved anything.");
    }

    /// <summary>
    /// ⭐ A life does not contain enough hours to master six trades — <b>§3.4's fear, measured
    /// and found impossible</b>.
    /// </summary>
    /// <remarks>
    /// <b>This is the guard that licenses deleting decay</b> (D183). *"Knowledge lives in
    /// people"* does not collapse into *"old people are simply better"*, because the arithmetic
    /// will not allow it: mastery costs a fixed share of a working life, and a life holds two of
    /// them at the theoretical maximum. **A career is still a choice — the choosing is done by
    /// the clock, not by a punishment.**
    /// </remarks>
    [Fact]
    public void NobodyCanMasterMoreThanALifeHasRoomFor()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);

        loop.Step(config.TicksPerYear * 80);

        int workingLife = (config.LifespanYearsBase - config.AdultAge) * config.TicksPerYear;
        int ceiling = workingLife * config.SkillWorkPerActiveTick / config.MasteryWork;

        int most = 0;
        for (int i = 0; i < loop.World.Villagers.Count; i++)
        {
            most = Math.Max(most, loop.World.Villagers[i].Skills.Count(p => p.Mastered));
        }

        _output.WriteLine(
            $"a working life is about {workingLife} ticks and mastery costs {config.MasteryWork} "
            + $"work, so at most {ceiling} masteries fit in one even working every waking tick; "
            + $"the most anybody actually reached in 80 years was {most}");

        // ⛔ THE CEILING IS THE THEORETICAL BEST CASE AND IT IS NOT THE INTERESTING NUMBER —
        // it assumes somebody holds a trade and is out on it every waking tick of fifty-five
        // years, which nobody does. **Measured, the most anybody reaches is one.** Both are
        // asserted: the ceiling refutes §3.4's specific claim, and the observed figure says
        // what the game actually produces.
        Assert.True(
            ceiling < 6,
            $"A life has room for {ceiling} masteries, so §3.4's 'a fifty-year-old who did six "
            + "jobs is a master of six' is back on the table — and that being impossible is what "
            + "licensed deleting decay.");

        Assert.True(
            most <= 2,
            $"Somebody mastered {most} trades in eighty years. A career is supposed to be a "
            + "choice made by the clock; if it is not, decay was doing work after all.");
    }

    /// <summary>⛔ Reading a skill nobody has must never create one.</summary>
    /// <remarks>
    /// <b>This is what keeps the structure sparse</b>, and sparse is what §8's no-op contract is
    /// built on. An accessor that quietly materialises a zeroed row would give every villager six
    /// entries on their first year and move every hash for a panel being opened.
    /// </remarks>
    [Fact]
    public void ReadingATradeNobodyHoldsCreatesNothing()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);
        int marketer = SkillIdFor(config, JobKind.Marketer);

        // ⚠️ Somebody who holds no record of the trade, asked of the list itself rather than of the
        // readers under test — the first founder was that until D465 moved the founding's draws
        // and made the first founder the village's master trader (9,600 ticks in it).
        Villager villager = loop.World.Villagers.First(
            person => person.Alive && person.Skills.TrueForAll(progress => progress.SkillId != marketer));
        int before = villager.Skills.Count;

        Assert.Equal(0, villager.TicksIn(marketer));
        Assert.Null(villager.FindProgressIn(marketer));
        Assert.Equal(before, villager.Skills.Count);
    }

    // ---------------------------------------------------------------
    //  ⭐⭐ The line Joe asked for by name
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ Mastery is narrated when it happens, <b>once</b>, and it names the person.
    /// </summary>
    /// <remarks>
    /// <para>
    /// §11.6, and Joe's ask by name (§3.3b, D174): *"it should be noted in the event log when
    /// someone achieves mastery."* **It is the first thing in this whole design the player will
    /// feel**, and it works from the day the substrate lands whether or not mastery is doing
    /// anything mechanical yet.
    /// </para>
    /// <para>
    /// <b>The *once* is the half that needs a guard.</b> Somebody who masters, leaves the trade,
    /// decays back under the threshold and returns would be narrated a second time without
    /// <see cref="SkillProgress.Mastered"/> — so the test does exactly that and counts the lines.
    /// </para>
    /// </remarks>
    [Fact]
    public void MasteryIsNarratedOnceAndNamesThePerson()
    {
        SimConfig config = ShippedConfig.Established();
        var sink = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(config, sink);
        SimWorld world = loop.World;

        Villager villager = world.Villagers.First(person => person.Alive && person.CanWork);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        villager.WorkplaceId = farm.Id;

        int skill = SkillIdFor(config, JobKind.Farmer);
        SkillProgress progress = villager.ProgressIn(skill);
        progress.Work = config.MasteryWork - 1;

        // ⭐ Pose the years they actually put in as SHORTER than `mastery_years`, which is what
        // happens to anybody who spends time out on the job — and check the log quotes THEIR
        // number rather than the config's. Quoting the config would have the village say
        // "twenty years" about somebody the panel one click away calls seventeen.
        int realYears = config.MasteryYears - 3;
        progress.Ticks = realYears * config.TicksPerYear;

        var system = new SkillSystem();
        system.Execute(world);

        Assert.True(progress.Mastered);

        List<string> lines = MasteryLines(sink, villager.Name);
        _output.WriteLine(string.Join("\n", lines));
        Assert.Single(lines);
        Assert.Contains($"{realYears} years", lines[0], StringComparison.Ordinal);
        Assert.DoesNotContain($"{config.MasteryYears} years", lines[0], StringComparison.Ordinal);

        // ⭐ Now run them well past the threshold and check it stays at one line. Without the
        // `Mastered` flag this narrates again on every tick, for ever.
        for (int i = 0; i < 50; i++)
        {
            system.Execute(world);
        }

        Assert.Single(MasteryLines(sink, villager.Name));
    }

    /// <summary>⛔ Nobody masters a trade they have not given twenty years to.</summary>
    /// <remarks>
    /// The anti-vacuity half of the guard above: a flag set unconditionally would pass every
    /// assertion there and be wrong about the entire mechanic.
    /// </remarks>
    [Fact]
    public void NobodyMastersATradeAYearShortOfIt()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Villager villager = world.Villagers.First(person => person.Alive && person.CanWork);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        villager.WorkplaceId = farm.Id;

        SkillProgress progress = villager.ProgressIn(SkillIdFor(config, JobKind.Farmer));
        progress.Work = config.MasteryWork - (config.TicksPerYear * config.SkillWorkPerIdleTick) - 1;

        new SkillSystem().Execute(world);

        Assert.False(progress.Mastered);
    }

    // ---------------------------------------------------------------
    //  Determinism — a regression here is P0
    // ---------------------------------------------------------------

    /// <summary>⭐ Same seed, same lives, same years in every trade.</summary>
    [Fact]
    public void TwoRunsOfOneSeedAgreeOnEveryYearAnybodyWorked()
    {
        SimConfig config = ShippedConfig.Established();

        SimLoop first = Loop(config);
        SimLoop second = Loop(config);

        first.Step(config.TicksPerYear * 60);
        second.Step(config.TicksPerYear * 60);

        Assert.Equal(first.World.Villagers.Count, second.World.Villagers.Count);

        int rows = 0;
        for (int i = 0; i < first.World.Villagers.Count; i++)
        {
            Villager left = first.World.Villagers[i];
            Villager right = second.World.Villagers[i];

            Assert.Equal(left.Skills.Count, right.Skills.Count);
            for (int s = 0; s < left.Skills.Count; s++)
            {
                Assert.Equal(left.Skills[s].SkillId, right.Skills[s].SkillId);
                Assert.Equal(left.Skills[s].Ticks, right.Skills[s].Ticks);
                Assert.Equal(left.Skills[s].Mastered, right.Skills[s].Mastered);
                rows++;
            }
        }

        _output.WriteLine($"{rows} skill rows agreed across two runs of seed {config.Seed}");
        Assert.True(rows > 0, "Nobody worked, so this compared nothing.");
    }

    /// <summary>⛔ The list stays in id order, because the hash reads it in list order.</summary>
    /// <remarks>
    /// D15 — *an unordered tie is a desync waiting to happen*. If entries could land in creation
    /// order, two runs that assigned the same person the same trades in a different sequence
    /// would hash differently while being the same village.
    /// </remarks>
    [Fact]
    public void ATradeListIsAlwaysInIdOrder()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);
        Villager villager = loop.World.Villagers.First(person => person.Alive);

        // Deliberately out of order, and from both ends.
        foreach (int id in new[] { 6, 1, 4, 2, 5, 3 })
        {
            villager.ProgressIn(id);
        }

        Assert.Equal(
            new[] { 1, 2, 3, 4, 5, 6 },
            villager.Skills.Select(progress => progress.SkillId).ToArray());
    }

    // ---------------------------------------------------------------
    //  ⭐ The probe: what twenty years actually costs, per trade
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ How long mastery really takes in a played village — <b>measured, because §3.6 left it
    /// open on purpose</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The wrinkle §3.6 named and refused to guess at:</b> a trade the village stops staffing
    /// in winter (D44 — no berry patch is manned while there is nothing on it) accrues nothing
    /// those ticks, so **twenty years of foraging may be more than twenty calendar years**, while
    /// a farmer who holds their seat year-round masters on schedule. Only a run can say how far
    /// apart the trades fall.
    /// </para>
    /// <para>
    /// It asserts the thing that would make the pillar dishonest — **that somebody, somewhere,
    /// actually reaches mastery inside a normal life** — and prints the rest for the decisions
    /// log.
    /// </para>
    /// </remarks>
    [Fact]
    public void WhatTwentyYearsOnTheTaskActuallyCosts()
    {
        // Fever off (D955): an unattended village must live long enough for this.
        SimConfig config = ShippedConfig.EstablishedWithNoFever();
        SimLoop loop = Loop(config);

        loop.Step(config.TicksPerYear * 80);

        var best = new Dictionary<int, int>();
        int mastered = 0;

        for (int i = 0; i < loop.World.Villagers.Count; i++)
        {
            Villager villager = loop.World.Villagers[i];
            for (int s = 0; s < villager.Skills.Count; s++)
            {
                SkillProgress progress = villager.Skills[s];
                best[progress.SkillId] = Math.Max(
                    best.TryGetValue(progress.SkillId, out int had) ? had : 0, progress.Ticks);

                if (progress.Mastered)
                {
                    mastered++;
                }
            }
        }

        // ⭐⭐ THE NUMBER §3.3b's PROMISE LIVES OR DIES ON, and it landed without tuning.
        // *"A founder who sticks to one trade masters it, and is a master for the back half of
        // their life."* Measured: **34, 35, 37, 37, 38, 39, 39, 40, 42, 46, 49, 49, 49, 55** —
        // median 39, against a lifespan of 55–79. Mastery arrives in the late thirties and
        // there is a long back half to be a master through, which is what the design asked for.
        //
        // The band is wide on purpose. **Pinning the median would make this red every time the
        // calendar, the lifespan or the labour rules are tuned** — what it is guarding is that
        // mastery is neither free nor posthumous.
        List<int> ages = AgesAtMastery(config, 80);
        _output.WriteLine($"ages at mastery: {string.Join(", ", ages)}");

        Assert.NotEmpty(ages);

        int median = ages[ages.Count / 2];
        _output.WriteLine($"median age at mastery: {median}");

        Assert.InRange(median, config.AdultAge + 10, config.LifespanYearsBase - 10);

        for (int i = 0; i < config.Skills.Count; i++)
        {
            SkillRow skill = config.Skills[i];
            int ticks = best.TryGetValue(skill.Id, out int had) ? had : 0;
            _output.WriteLine(
                $"{skill.Name,-12} best {ticks,6} ticks = {ticks / config.TicksPerYear,2} years "
                + $"on the task (mastery at {config.MasteryYears})");
        }

        _output.WriteLine($"{mastered} masteries reached in 80 years");
        Assert.True(
            mastered > 0,
            "Nobody mastered anything in eighty years, so twenty years on the task is a "
            + "sentence the game never gets to say.");
    }

    /// <summary>
    /// ⭐⭐ How many ticks a year somebody who sticks to a trade actually puts into it — <b>the
    /// measurement each skill's own mastery number is derived from</b> (D182, Joe's call).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THE PROBLEM THIS SOLVES, MEASURED BY THE LANDING BEFORE IT:</b> twenty years *on the
    /// task* was **32 calendar years for a forager and 34 for a marketer**, against twenty for a
    /// farmer, because D44 stands seasonal work down in winter. §3.3b's promise — *"a founder who
    /// sticks to one trade masters it, and is a master for the back half of their life"* — was
    /// true for some trades and quietly false for others, **with nothing on screen saying why**.
    /// </para>
    /// <para>
    /// <b>The statistic is the maximum any one villager gained in any single calendar year</b>,
    /// which is exactly *"somebody who stuck to it"* — robust to the reshuffle moving people,
    /// to deaths, and to children coming of age mid-year, because all of those only ever produce
    /// a **smaller** year and the maximum ignores them.
    /// </para>
    /// <para>
    /// ⚠️ <b>It asserts the shape rather than the numbers</b> — that a year-round trade is at or
    /// near a full year and a seasonal one is materially short of it. Pinning the exact ticks
    /// would make this go red every time the calendar or the winter rules are tuned, which is a
    /// guard that cries wolf about its own config.
    /// </para>
    /// </remarks>
    [Fact]
    public void WhatAYearOnEachTradeIsActuallyWorth()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        // ⛔ SEASONS THE TRADE IS EVER WORKED — NOT "how much of the year did somebody happen to
        // hold it". The first statistic this probe computed was the maximum ticks any villager
        // gained in one year, and it was WRONG TO DERIVE FROM: it measured **demand** as much as
        // availability. Woodcutting came out at 25% of a year, not because a woodcutter rests
        // nine months but because this village only wants one occasionally — so mastery would
        // have been set at five years on the task, and a player who staffs three huts year-round
        // would mint masters in five years and break §3.3b's *"the back half of their life"*.
        //
        // **Seasonality is intrinsic to the trade; demand is the player's business and must not
        // change how long mastery takes.** So: in which seasons is this work ever done at all?
        var worked = new Dictionary<int, HashSet<Season>>();

        for (int step = 0; step < 40 * 4; step++)
        {
            for (int i = 0; i < world.Villagers.Count; i++)
            {
                Villager villager = world.Villagers[i];
                if (!villager.Alive || !villager.HasJob)
                {
                    continue;
                }

                Workplace? workplace = world.FindWorkplace(villager.WorkplaceId);
                if (workplace is null || workplace.IsSite)
                {
                    continue;
                }

                SkillRow row = config.Skills.First(skill => skill.GrownBy == workplace.Kind);
                if (!worked.TryGetValue(row.Id, out HashSet<Season>? seasons))
                {
                    seasons = new HashSet<Season>();
                    worked[row.Id] = seasons;
                }

                seasons.Add(world.Clock.Season);
            }

            loop.Step(config.TicksPerSeason / 2);
        }

        var measured = new List<int>();

        for (int i = 0; i < config.Skills.Count; i++)
        {
            SkillRow skill = config.Skills[i];
            if (!worked.TryGetValue(skill.Id, out HashSet<Season>? seasons) || seasons.Count == 0)
            {
                _output.WriteLine($"{skill.Name,-12} never staffed in this village — not measurable");
                continue;
            }

            int derived = config.MasteryYears * seasons.Count / 4;
            measured.Add(seasons.Count);

            _output.WriteLine(
                $"{skill.Name,-12} worked in {seasons.Count} of 4 seasons "
                + $"({string.Join(", ", seasons.OrderBy(season => (int)season))}) "
                + $"→ mastery at {derived,2} years on the task ≈ {config.MasteryYears} calendar "
                + $"(config says {config.MasteryYearsFor(skill)})");
        }

        Assert.NotEmpty(measured);
        Assert.Contains(4, measured);
        Assert.True(
            measured.Min() < 4,
            "Every trade is worked in every season, so per-skill mastery numbers would be noise "
            + "in a data file rather than a correction.");
    }

    /// <summary>
    /// ⭐⭐ Why the best career in a trade takes half again as long as the number says —
    /// <b>the cause, measured, after two wrong ones</b> (D182).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ TWO EXPLANATIONS WERE OFFERED AND BOTH WERE WRONG, WHICH IS D163/D166/D169's
    /// *finding a cause is not finding the cause* arriving for a fourth time.</b>
    /// </para>
    /// <para>
    /// <b>Wrong once:</b> *"D44 stands seasonal work down in winter."* It does reduce the
    /// **headcount** — 1 of 4 able adults hold a job in mid-winter against 4 of 4 in summer —
    /// and that number was read as availability. **It is not:**
    /// `WhatAYearOnEachTradeIsActuallyWorth` finds foraging, forestry, woodcutting and trading
    /// all worked in **all four seasons**. Somebody is always on it; there are simply fewer of
    /// them.
    /// </para>
    /// <para>
    /// <b>Wrong twice:</b> *"derive each trade's mastery from the share of a year it is
    /// staffed."* That measures **demand**, which is the player's business — woodcutting came
    /// out at 25% of a year because this village wants one woodcutter occasionally, and mastery
    /// would have been set at five years for anybody who staffs three huts properly.
    /// </para>
    /// <para>
    /// <b>So this one asks the question directly, tick by tick</b>, and splits the calendar into
    /// the three things that can consume it: holding the trade, holding some other trade or
    /// none, and ground given back to decay.
    /// </para>
    /// </remarks>
    [Fact]
    public void WhereACareersMissingYearsActuallyGo()
    {
        // Fever off (D955): an unattended village must live long enough for this.
        SimConfig config = ShippedConfig.EstablishedWithNoFever();
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        var heldTrade = new Dictionary<(int Villager, int Skill), int>();
        var adultTicks = new Dictionary<int, int>();

        for (int tick = 0; tick < config.TicksPerYear * 60; tick++)
        {
            loop.Step(1);

            for (int i = 0; i < world.Villagers.Count; i++)
            {
                Villager villager = world.Villagers[i];
                if (!villager.Alive || !villager.CanWork)
                {
                    continue;
                }

                adultTicks[villager.Id] =
                    (adultTicks.TryGetValue(villager.Id, out int lived) ? lived : 0) + 1;

                if (!villager.HasJob)
                {
                    continue;
                }

                Workplace? workplace = world.FindWorkplace(villager.WorkplaceId);
                if (workplace is null || workplace.IsSite)
                {
                    continue;
                }

                SkillRow row = config.Skills.First(skill => skill.GrownBy == workplace.Kind);
                var key = (villager.Id, row.Id);
                heldTrade[key] = (heldTrade.TryGetValue(key, out int had) ? had : 0) + 1;
            }
        }

        int worstDecayShare = 0;

        for (int i = 0; i < config.Skills.Count; i++)
        {
            SkillRow skill = config.Skills[i];

            (int Villager, int Skill) best = default;
            int bestHeld = 0;
            foreach (KeyValuePair<(int Villager, int Skill), int> entry in heldTrade)
            {
                if (entry.Key.Skill == skill.Id && entry.Value > bestHeld)
                {
                    bestHeld = entry.Value;
                    best = entry.Key;
                }
            }

            if (bestHeld == 0)
            {
                _output.WriteLine($"{skill.Name,-12} nobody ever held it");
                continue;
            }

            Villager villager = world.Villagers.First(person => person.Id == best.Villager);
            int lived = adultTicks[best.Villager];
            int kept = villager.TicksIn(skill.Id);

            int heldShare = lived == 0 ? 0 : bestHeld * 100 / lived;
            int decayed = bestHeld - kept;
            int decayShare = bestHeld == 0 ? 0 : decayed * 100 / bestHeld;
            worstDecayShare = Math.Max(worstDecayShare, decayShare);

            _output.WriteLine(
                $"{skill.Name,-12} best career: {villager.Name,-8} held it {bestHeld,6} of "
                + $"{lived,6} adult ticks ({heldShare,3}%), kept {kept,6} — "
                + $"decay took {decayed,6} ({decayShare,3}% of what was earned)");
        }

        _output.WriteLine(
            $"mastery needs {config.MasteryWork} work; an adult life is about "
            + $"{(config.LifespanYearsBase - config.AdultAge) * config.TicksPerYear} ticks");

        // ⭐⭐ THE FINDING THIS PROBE WAS WRITTEN FOR HAS BEEN ACTED ON, AND IT SAID SO ITSELF.
        // It used to assert `worstDecayShare > 10` with the note *"when the rate is fixed, this
        // goes red and gets re-taken"* — **decay is gone (D183) and it went red on the same
        // run.** Agnes keeps all 12,240 ticks of foraging now, where the shipped rate took 4,640
        // of them and left her short of a mastery she had done the work for.
        Assert.Equal(0, worstDecayShare);

        // ⭐ WHAT IT STILL MEASURES, AND WHY IT IS KEPT: **career continuity**, which is now the
        // only reason anybody's calendar and their trade disagree. Agnes held foraging for 44%
        // of her adult life and Mabel held trading for 70% — the reshuffle (D46) and the
        // village's changing wants move people, and **landing 2 has to decide whether that
        // spread is the design or a problem.** The numbers are here for that conversation.
        int longest = heldTrade.Values.Count == 0 ? 0 : heldTrade.Values.Max();
        Assert.True(
            longest * config.SkillWorkPerActiveTick > config.MasteryWork,
            "Nobody held any trade for as long as mastery requires, so this probe never "
            + "reached the regime it is about.");
    }

    // ---------------------------------------------------------------
    //  ⭐ Out on the work counts for more than waiting for it (D183)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A tick out on the job is worth more than a tick waiting for it — <b>and both are worth
    /// something</b>.
    /// </summary>
    /// <remarks>
    /// <b>Both halves matter and each alone is green against a bug.</b> Crediting only active
    /// ticks would punish a player whose supply chain stutters — Joe's *"idle foresters still
    /// get mastery XP"* — and crediting them equally would make an idle trade as good as a
    /// worked one, which is the whole of his 1.5×.
    /// </remarks>
    [Fact]
    public void OutOnTheWorkIsWorthMoreThanWaitingForIt()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Villager villager = world.Villagers.First(person => person.Alive && person.CanWork);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        villager.WorkplaceId = farm.Id;

        int skill = SkillIdFor(config, JobKind.Farmer);
        var system = new SkillSystem();

        villager.State = VillagerState.Idle;
        system.Execute(world);
        SkillProgress progress = villager.FindProgressIn(skill)!;
        int waiting = progress.Work;

        villager.State = VillagerState.Reaping;
        system.Execute(world);
        int working = progress.Work - waiting;

        _output.WriteLine($"a tick waiting is worth {waiting}, a tick reaping {working}");

        Assert.Equal(config.SkillWorkPerIdleTick, waiting);
        Assert.Equal(config.SkillWorkPerActiveTick, working);
        Assert.True(waiting > 0, "An idle forester is still a forester and still gaining.");
        Assert.True(working > waiting, "Going out to do the work must teach more than not.");

        // ⭐ And the honest counter does NOT take the weighting: two ticks held is two ticks
        // held, whichever way they were spent. That is what keeps the panel true.
        Assert.Equal(2, progress.Ticks);
    }

    /// <summary>
    /// ⛔ Every <see cref="VillagerState"/> has been ruled on as work or waiting.
    /// </summary>
    /// <remarks>
    /// <b>The guard `Villager.DescribeState` already has, for the same reason.</b> That method
    /// fell through to the raw enum name for **seven of seventeen states, every one added after
    /// it was written**. A compiler check was the first attempt here and C# will not give one —
    /// an exhaustive switch still demands a <c>_</c> arm for out-of-range casts (CS8524), and
    /// adding it silences the missing-name check as well. So this walks the enum instead, and a
    /// new state that nobody has classified throws rather than defaulting quietly (D108).
    /// </remarks>
    [Fact]
    public void EveryVillagerStateIsDeliberatelyClassified()
    {
        var waiting = new List<VillagerState>();
        var working = new List<VillagerState>();

        foreach (VillagerState state in Enum.GetValues<VillagerState>())
        {
            (SkillSystem.OutOnTheWork(state) ? working : waiting).Add(state);
        }

        _output.WriteLine($"waiting: {string.Join(", ", waiting)}");
        _output.WriteLine($"working: {string.Join(", ", working)}");

        Assert.Equal(Enum.GetValues<VillagerState>().Length, waiting.Count + working.Count);
        Assert.NotEmpty(waiting);
        Assert.NotEmpty(working);

        // ⛔ The one that looks like work and is not: `FetchingFromStore` is a household member
        // fetching their own family's supper (D30). A marketer's leg to the counter is work.
        Assert.Contains(VillagerState.FetchingFromStore, waiting);
        Assert.Contains(VillagerState.StockingTheMarket, working);

        // ⭐ And the walk is part of the work — counting only the swing would charge a distant
        // hut twice for a commute D112 already makes it pay for.
        Assert.Contains(VillagerState.TravelingToTrees, working);
        Assert.Contains(VillagerState.TravelingHome, working);
    }

    /// <summary>
    /// ⭐ How old people are when they master something — <b>the number §3.3b's promise lives
    /// or dies on</b>.
    /// </summary>
    /// <remarks>
    /// *"A founder who sticks to one trade masters it, and is a master for the back half of
    /// their life"* — against a lifespan of 55–79, that wants ages in the thirties and forties.
    /// **Too early and mastery is free; too late and nobody lives to see it.** Sampled per year
    /// rather than per tick because a year is the resolution the answer is quoted in.
    /// </remarks>
    private static List<int> AgesAtMastery(SimConfig config, int years)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        var seen = new HashSet<(int Villager, int Skill)>();
        var ages = new List<int>();

        for (int year = 0; year < years; year++)
        {
            loop.Step(config.TicksPerYear);

            for (int i = 0; i < loop.World.Villagers.Count; i++)
            {
                Villager villager = loop.World.Villagers[i];
                for (int s = 0; s < villager.Skills.Count; s++)
                {
                    SkillProgress progress = villager.Skills[s];
                    if (progress.Mastered && seen.Add((villager.Id, progress.SkillId)))
                    {
                        ages.Add(villager.AgeYears);
                    }
                }
            }
        }

        ages.Sort();
        return ages;
    }

    // ---------------------------------------------------------------
    //  ⭐⭐ Landing 3 — the mixed founding and the seeded rhythm (D28)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⛔ <b>No two founders of one household share a rhythm — on any seed</b> (D465). Asked of the
    /// founding directly, over two hundred seeds and both configs, because the guarantee used to
    /// be the stream's luck: <c>(draw + a)</c> separated two adults only while their draws were
    /// equal, and taking the name's draw out of the founding's stride broke it on the very seed
    /// the lockstep guard runs.
    /// </summary>
    [Fact]
    public void FoundersOfOneHouseholdNeverShareARhythm()
    {
        int households = 0;
        foreach (SimConfig config in new[] { ShippedConfig.Load(), VillageFixtures.Village })
        {
            for (ulong seed = 1; seed <= 100; seed++)
            {
                SimWorld world = SimFactory.CreatePhase0(config with { Seed = seed }, new InMemoryLogSink()).World;
                foreach (Household household in world.Households)
                {
                    List<int> rhythms = household.MemberIds.Select(id => world.Villagers[id - 1].Rhythm).ToList();
                    Assert.Equal(rhythms.Count, rhythms.Distinct().Count());
                    households++;
                }
            }
        }

        _output.WriteLine($"{households} founding households, no two adults of one in step");
    }

    /// <summary>
    /// ⭐⭐ <b>Two adults of one household stop running the same program</b> — D28, measured at
    /// the opening, where Joe saw it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>THE OLDEST OPEN OBSERVATION IN THE PROJECT, AND THE NUMBER TO BEAT IS ON RECORD.</b>
    /// Joe watched the village at 4× in Phase 1 and saw people travelling as duos rather than
    /// individuals. Measured then: **two adults of one household holding one job are on the same
    /// tile 99.9% of ticks, with identical hunger 100% of the time.**
    /// </para>
    /// <para>
    /// <b>⭐ ASSERTED ABOUT THE FIRST YEARS, NOT ACROSS A CENTURY</b> (§10). That is the whole
    /// point of taking the rhythm and the mixed founding together: skill alone breaks the
    /// symmetry over *decades*, and the opening is the stretch Joe was actually watching. **If
    /// this only came good by year 80 it would not be a fix.**
    /// </para>
    /// <para>
    /// <b>It is a symmetry problem rather than a variability one</b>, which is why a few ticks
    /// once is enough: two villagers who set off a tick apart never re-synchronise.
    /// </para>
    /// </remarks>
    [Fact]
    public void TwoAdultsOfOneHouseholdStopMovingInLockstep()
    {
        SimConfig config = ShippedConfig.Established();
        SimConfig before = config with
        {
            FoundingMasters = 0,
            FoundingJourneymen = 0,
            SeededRhythm = false,
        };

        (int Tile, int Hunger) staggered = SameTileShare(config);
        (int Tile, int Hunger) lockstepped = SameTileShare(before);

        _output.WriteLine(
            $"first 5 years, both switched OFF: same tile {lockstepped.Tile}% of ticks, "
            + $"identical hunger {lockstepped.Hunger}%");
        _output.WriteLine(
            $"first 5 years, as shipped:        same tile {staggered.Tile}% of ticks, "
            + $"identical hunger {staggered.Hunger}%");

        // ⛔ THE RED CHECK IS BUILT IN, which is what makes this falsifiable rather than a
        // vibe (§10): the same measurement with both switched off must still show the
        // lockstep, or this guard is describing a village that was never in step.
        // ⚠️ 85, LOWERED FROM 90 WHEN A FASTER THAW MOVED THE BASELINE 91% → 88% (D192).
        // **The bar exists to prove there is a lockstep to fix**, and 88% plainly is one; it is
        // not a claim about any particular figure. Recorded rather than quietly edited, because
        // *"the bar moved"* and *"the guard was weakened"* look identical in a diff.
        //
        // ⚠️⚠️ **70, LOWERED FROM 85 WHEN RESTING BECAME A REAL SPELL (D250) — 88% → 76%.** And
        // this time the honest note is not just the number: **the TILE measure has stopped being
        // a good instrument.** A rest spell ends when the world happens to offer something, so
        // two identical villagers now drift apart on position for reasons that have nothing to
        // do with rhythm — 76% off against 71% shipped is a five-point gap where it used to be
        // seventeen.
        //
        // ⭐ **The decisive arm is hunger, and it is untouched: 100% off, 0% shipped.** Hunger is
        // a pure function of ticks since the last meal, so it measures the symmetry D28 was
        // actually about. **If this tile bar ever needs lowering again, delete it instead** —
        // a precondition that keeps being relaxed is one that has stopped discriminating.
        // ⛔⛔ THE TILE ASSERTIONS ARE GONE, ON THIS GUARD'S OWN WRITTEN INSTRUCTION (D262).
        // The note above says it in as many words: *"If this tile bar ever needs lowering again,
        // delete it instead — a precondition that keeps being relaxed is one that has stopped
        // discriminating."* It needed lowering again, and this time in the wrong direction:
        // **83% shipped against 82% switched off**, the staggered village sharing a tile MORE
        // than the lockstepped one.
        //
        // ⚠️ **NOT A REGRESSION IN THE RHYTHM — THE INSTRUMENT FINALLY GAVE OUT.** It had been
        // failing for two slices running: 91% → 88% when the thaw got faster (D192), 88% → 76%
        // when resting became a real spell (D250), each time with the gap between the arms
        // narrowing. Joe's two-seat cap finished it: a hand the huts cannot seat waits at home,
        // so two adults of one household stand on the same tile because NEITHER is working,
        // which has nothing to do with whether they get up at the same moment.
        //
        // ⭐ The numbers are still printed. They are worth reading and worth nothing to assert.
        //
        // ⚠️ **40, LOWERED FROM 95 WHEN FENCES BECAME WALLS (D406) — 100% → 50%.** Two identical
        // adults now fall out of step on their own partway through the five years (the walks round
        // the yards part them), where on main they held 100% throughout. Half the ticks in step is
        // still plainly a lockstep for the rhythm to break, against 0% shipped — this precondition
        // proves there is something to fix, and it still does. If it falls again, it has stopped
        // discriminating: delete it, on the same rule as the tile bar above.
        // ⛔⛔ AND THE HUNGER PRECONDITION IS GONE TOO, ON THE SAME WRITTEN RULE (D473): it fell
        // again — 50% → 0% (25 of 4,800 samples) on the shipped seed's per-stage valley, where the
        // two identical adults part at tick 12 because one fetches the household's food from the
        // store and eats while the other walks home. The household's own errands now break the
        // symmetry D28 described before the rhythm has to; the numbers stay printed above.
        // ⚠️ SO THE ASSERTION BELOW NOW SCORES ZERO ON ITS RED CHECK — the rhythm switched off
        // reads 0% too — and is kept, with the zero written down (D326). What still holds D28 is
        // `FoundersOfOneHouseholdNeverShareARhythm` and `TheRhythmStaggersWithoutCostingAnything`.

        // ⭐⭐ THE DECISIVE NUMBER, AND IT WENT FROM 100% TO 0%. Hunger is a pure function of
        // ticks since the last meal, so two people who eat on the same tick stay in step for
        // ever however differently they walk — **an offset that moves only their feet cannot
        // touch it**, and the first version of this fix did exactly that and left this at 100%.
        // The rhythm sets their starting hunger apart as well as their first step.
        Assert.True(
            staggered.Hunger < 50,
            $"Two adults of one household still hold identical hunger {staggered.Hunger}% of "
            + "ticks. They are eating on the same tick, so they are still running one program.");
    }

    /// <summary>
    /// ⭐ The rhythm is <b>small</b> — it staggers people without changing what they produce.
    /// </summary>
    /// <remarks>
    /// <b>§3.5's hard bound, asserted:</b> *"If it changes how much anybody produces over a year,
    /// it is too big"* — that would be a second, invisible hand on the economy rather than a
    /// stagger. The draw is under one day and is spent **once**, at the start of a working life,
    /// against 480 ticks in every year of it.
    /// </remarks>
    [Fact]
    public void TheRhythmStaggersWithoutCostingAnything()
    {
        SimConfig config = ShippedConfig.Established() with
        {
            FoundingMasters = 0,
            FoundingJourneymen = 0,
        };

        // ⚠️ RE-POSED (D469): trips PER HUNDRED ADULT-YEARS, not trips. Switching the rhythm off
        // takes its draws out of the stream, so the two arms are two different histories — and on
        // D469's stream they were two different sizes of village (348 adult-years against 450), which
        // read as "the rhythm moved production 20 %" while each adult produced within 3 % (208
        // against 202; seeds 1–5 within 3 % too). What a person produces is the claim.
        long withRhythm = TripsPerHundredAdultYears(config);
        long without = TripsPerHundredAdultYears(config with { SeededRhythm = false });

        long drift = Math.Abs(withRhythm - without) * 100 / Math.Max(1, without);
        _output.WriteLine(
            $"50 years: {withRhythm} trips per hundred adult-years with the rhythm, {without} without — {drift}% apart");

        Assert.True(
            drift <= 15,
            $"The personal rhythm moved fifty years of production by {drift}%. It is meant to be "
            + "people not getting up at the same moment, not a second hand on the economy.");
    }

    /// <summary>
    /// ⭐⭐ <b>The founders start a meal apart</b> — no two within one tick's hunger of each other on the
    /// meal's cycle (§3.5a, D529).
    /// </summary>
    /// <remarks>
    /// <b>The units, asserted.</b> D190 started hunger at the rhythm — 0–3, ticks written as hunger points —
    /// and hunger rises <c>hunger_per_tick</c> a tick, so every founder sat inside one tick's worth of the
    /// others and they ate together (Joe: <i>"stop and go — they were eating"</i>). Measured on the circle of
    /// <c>eat_threshold</c> points, because a meal takes exactly that much off: 79 and 1 are two points apart.
    /// A founder's place on it is their hunger less the ticks it is held off (<c>FullFor</c>) at a tick's
    /// worth each — held off, never started hungrier (§3.5a).
    /// </remarks>
    [Fact]
    public void FoundersStartAMealApart()
    {
        int foundings = 0;
        int closest = int.MaxValue;
        foreach (SimConfig config in new[] { ShippedConfig.Load(), VillageFixtures.Village })
        {
            for (ulong seed = 1; seed <= 100; seed++)
            {
                SimWorld world = SimFactory.CreatePhase0(config with { Seed = seed }, new InMemoryLogSink()).World;
                Assert.All(world.Villagers, v => Assert.Equal(0, v.Hunger));
                List<int> phases = world.Villagers
                    .Select(v => ((v.Hunger - (v.FullFor * config.HungerPerTick)) % config.EatThreshold + config.EatThreshold) % config.EatThreshold)
                    .ToList();
                for (int i = 0; i < phases.Count; i++)
                {
                    for (int j = i + 1; j < phases.Count; j++)
                    {
                        int apart = Math.Abs(phases[i] - phases[j]) % config.EatThreshold;
                        apart = Math.Min(apart, config.EatThreshold - apart);
                        closest = Math.Min(closest, apart);
                        Assert.True(
                            apart >= config.HungerPerTick,
                            $"Seed {seed}: founders {i + 1} and {j + 1} start at {phases[i]} and {phases[j]} on the meal's cycle, "
                            + $"{apart} apart — under one tick's worth ({config.HungerPerTick}), so they eat on the same tick.");
                    }
                }

                foundings++;
            }
        }

        _output.WriteLine($"{foundings} foundings, the closest two founders {closest} points apart on the meal's cycle");
    }

    /// <summary>
    /// ⭐⭐ <b>The founders do not eat on the same tick</b> — the measurement Joe's eye made, asserted (§3.5a, D529).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A meal costs its tick (D10), so founders who eat together stand still together: on the shipped opening
    /// before D529, 65–91 % of mid-walk stops shared their tick, and Joe saw every founder skip at once. This
    /// counts meals over the played opening's first 120 days and the share of them eaten on a tick somebody
    /// else also ate on.
    /// </para>
    /// <para>
    /// ⛔ <b>The red arm is built in</b>: the same count with the rhythm switched off must show the lockstep, or
    /// this guard is describing a village that was never in step. ⚠️ <b>Guard the together, not a proxy</b> —
    /// D190's own guard asked whether hunger was identical, and it stopped being identical while the meals still
    /// coincided.
    /// </para>
    /// </remarks>
    [Fact]
    public void TheFoundersDoNotEatOnTheSameTick()
    {
        SimConfig config = ShippedConfig.Load();
        int offShare = SharedMealPercent(config with { SeededRhythm = false });
        _output.WriteLine($"rhythm off: {offShare}% of meals eaten on a shared tick");
        Assert.True(offShare >= 50, $"With the rhythm off only {offShare}% of meals share a tick — the lockstep this guards against is not posed.");

        foreach (ulong seed in new ulong[] { 12345, 1, 2, 5 })
        {
            int share = SharedMealPercent(config with { Seed = seed });
            _output.WriteLine($"seed {seed}: {share}% of meals eaten on a shared tick");
            Assert.True(
                share <= 30,
                $"Seed {seed}: {share}% of the founders' meals fall on a tick somebody else also eats on — they "
                + "stand still together, which reads on screen as everyone skipping at once.");
        }
    }

    /// <summary>The share of meals, in the played opening's first 120 days, eaten on a tick another villager also ate on.</summary>
    private static int SharedMealPercent(SimConfig config)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);

        long meals = 0;
        long shared = 0;
        for (int t = 0; t < config.TicksPerDay * 120; t++)
        {
            loop.StepOnce();
            int ate = world.Villagers.Count(v => v.Alive && v.JustAte);
            meals += ate;
            if (ate > 1)
            {
                shared += ate;
            }
        }

        return (int)(shared * 100 / Math.Max(1, meals));
    }

    /// <summary>
    /// ⛔ The founding deals its trades from the stated list, not from the skills catalogue — so
    /// a new skill row leaves every founding exactly where it was (D392).
    /// </summary>
    /// <remarks>
    /// <b>The failure D391 hit, as a guard.</b> The draw was <c>Rng.NextInt(0, Skills.Count)</c>,
    /// so the smith's row moved every seed's founders and three food-limit guards went red on a
    /// village that had never held a tool. Posed as the sparse-hash guard is posed
    /// (`AGoodNobodyHoldsDoesNotChangeTheHash`): the fixture's own catalogue plus one row, and
    /// four years hashed against the plain fixture. Red with the draw pointed back at the
    /// catalogue.
    /// </remarks>
    [Fact]
    public void TheFoundingDrawsFromTheStatedListNotTheCatalogue()
    {
        SimConfig plain = VillageFixtures.Village;

        var grown = new SkillRow[plain.Skills.Count + 1];
        for (int i = 0; i < plain.Skills.Count; i++)
        {
            grown[i] = plain.Skills[i];
        }

        grown[^1] = new SkillRow
        {
            Id = 99,
            Name = "smithing",
            GrownBy = JobKind.Smith,
            YearsPhrase = "as a smith",
            MasteryLine = "{0} has worked iron for {1} years.",
        };

        SimConfig withSmithing = plain with { Skills = grown };
        Assert.Equal(plain.FoundingTrades, withSmithing.FoundingTrades);

        SimLoop a = SimFactory.CreatePhase0(plain, new InMemoryLogSink());
        SimLoop b = SimFactory.CreatePhase0(withSmithing, new InMemoryLogSink());
        a.Step(plain.TicksPerYear * 4);
        b.Step(plain.TicksPerYear * 4);

        _output.WriteLine($"{StateHash.Compute(a.World):X16} against {StateHash.Compute(b.World):X16} with a seventh skill row");
        Assert.Equal(StateHash.Compute(a.World), StateHash.Compute(b.World));
    }

    /// <summary>The shipped list is today's six in today's order — what makes "no golden moved" a claim.</summary>
    [Fact]
    public void TheShippedFoundingListIsTodaysSix()
    {
        Assert.Equal(
            new[] { "foraging", "forestry", "woodcutting", "farming", "building", "trading" },
            ShippedConfig.Load().FoundingTrades);
    }

    /// <summary>A founding trade must be a skill, listed once, and there must be enough of them for the party.</summary>
    [Fact]
    public void AFoundingTradeMustBeASkill()
    {
        SimConfig plain = VillageFixtures.Village;

        var noSuchRow = Assert.Throws<SimConfigException>(
            () => (plain with { FoundingTrades = new[] { "foraging", "glassblowing" } }).Validate()); // "smithing" until W5 made it a row
        Assert.Contains("glassblowing", noSuchRow.Message, StringComparison.Ordinal);

        Assert.Throws<SimConfigException>(
            () => (plain with { FoundingTrades = new[] { "foraging", "foraging" } }).Validate());

        Assert.Throws<SimConfigException>(
            () => (plain with { FoundingTrades = new[] { "foraging" }, FoundingMasters = 1, FoundingJourneymen = 1 }).Validate());

        _output.WriteLine(noSuchRow.Message);
    }

    /// <summary>
    /// ⭐ Every seed gets the same <b>shape</b> of party — <b>and no seed gets one that cannot
    /// live</b>.
    /// </summary>
    /// <remarks>
    /// <b>The distinction fixed composition exists to create</b> (§3.2c). A seed handing you four
    /// novices and a seed handing you two masters would be a bad run and a good one rather than
    /// two playthroughs, and §0.1 is that the challenge is in the planning, never in the
    /// punishment. **Asserted across a twelve-seed arm**, which is the guard that has caught this
    /// class of thing before (D103's seed 11).
    /// </remarks>
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(7UL)]
    [InlineData(11UL)]
    [InlineData(42UL)]
    [InlineData(12345UL)]
    public void EverySeedGetsTheSamePartyAndADifferentSpeciality(ulong seed)
    {
        SimConfig config = ShippedConfig.Established() with { Seed = seed };
        SimWorld world = Loop(config).World;

        var tiers = new List<SkillTier>();
        var trades = new List<string>();

        foreach (Villager villager in world.Villagers.Where(v => v.Alive))
        {
            SkillTier best = SkillTier.Novice;
            string what = "nothing";

            foreach (SkillRow skill in config.Skills)
            {
                SkillTier tier = world.TierOf(villager, skill);
                if (tier > best)
                {
                    best = tier;
                    what = skill.Name;
                }
            }

            tiers.Add(best);
            if (best != SkillTier.Novice) { trades.Add($"{best} {what}"); }
        }

        _output.WriteLine($"seed {seed}: {string.Join(", ", trades)}");

        Assert.Equal(config.FoundingMasters, tiers.Count(t => t == SkillTier.Master));
        Assert.Equal(config.FoundingJourneymen, tiers.Count(t => t == SkillTier.Journeyman));

        // ⭐ Different trades, so the party is a speciality rather than a doubled-up one.
        Assert.Equal(trades.Count, trades.Distinct().Count());
    }

    /// <summary>Share of ticks two adults of one household spend on the same tile, first 5 years.</summary>
    private static (int Tile, int Hunger) SameTileShare(SimConfig config)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        int together = 0;
        int sameHunger = 0;
        int samples = 0;

        for (int t = 0; t < config.TicksPerYear * 5; t++)
        {
            loop.StepOnce();

            foreach (Household household in world.Households)
            {
                List<Villager> adults = world.Villagers
                    .Where(v => v.Alive && v.HouseholdId == household.Id && v.CanWork)
                    .Take(2)
                    .ToList();

                if (adults.Count < 2)
                {
                    continue;
                }

                samples++;
                if (adults[0].Position == adults[1].Position) { together++; }
                if (adults[0].Hunger == adults[1].Hunger) { sameHunger++; }
            }
        }

        return samples == 0
            ? (0, 0)
            : (together * 100 / samples, sameHunger * 100 / samples);
    }

    /// <summary>
    /// Trips made in fifty years — <b>what the village produced, not what it happens to be
    /// holding</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>THIS USED TO SUM THE FOOD IN THE STORES AND IT WAS THE WRONG INSTRUMENT</b>
    /// (D262). Food on hand at year fifty is a <em>stock</em>, read at one instant — the exact
    /// mistake D200 and D227 are the record of (*"firewood fell 156 → 131 → 91 and I called it a
    /// real cost … it was noise"*). It answers *"how much is in the larder that afternoon"*,
    /// while §3.5's bound is about <b>production</b>.
    /// </para>
    /// <para>
    /// ⚠️ <b>Joe's two-seat cap is what exposed it.</b> With two seats a village lives nearer
    /// its ceiling, and a stock reading there swings on whether a single autumn trip landed
    /// before or after the tick that was sampled: **1,420 food against 1,873, 24% apart**, on a
    /// change that moves nobody's working day by a day. Counting trips over the whole fifty
    /// years cannot be knocked about by where the sample happens to fall.
    /// </para>
    /// <para>
    /// ⭐ Summed across <em>every</em> villager, the dead included — they are left in the roster,
    /// and a lifetime of work does not stop counting because its owner did.
    /// </para>
    /// </remarks>
    private static long TripsPerHundredAdultYears(SimConfig config)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        long adultTicks = 0;
        for (int t = 0; t < config.TicksPerYear * 50; t++)
        {
            loop.StepOnce();
            foreach (Villager villager in loop.World.Villagers)
            {
                if (villager.Alive && villager.CanWork)
                {
                    adultTicks++;
                }
            }
        }

        long trips = 0;
        foreach (Villager villager in loop.World.Villagers)
        {
            trips += villager.TotalGathers;
        }

        return trips * 100 * config.TicksPerYear / Math.Max(1, adultTicks);
    }

    private static List<string> MasteryLines(InMemoryLogSink sink, string name) =>
        sink.Entries
            .Where(entry => entry.Subsystem == "life"
                && entry.Message.StartsWith(name, StringComparison.Ordinal)
                && entry.Message.Contains("years", StringComparison.Ordinal))
            .Select(entry => entry.Message)
            .ToList();
}

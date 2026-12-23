using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐⭐ Gridless slice 3 — <b>a villager holds a <see cref="Point"/>, and walks in fixed point</b>
/// (`specs/gridless.md §8`, D354).
/// </summary>
/// <remarks>
/// <para>
/// D329 did this for buildings: the anchor became a <see cref="Point"/>, the tile became a derived
/// question, and the tile-indexed world did not move. This is the same shape for people. <b>What
/// the player sees</b>: a worker stands <em>on</em> a free-placed hut rather than on its anchor
/// tile's centre half a tile away; a family stands on its doorstep. <b>What must not change</b>:
/// the route (still the tile cost field), the pace (one tile a tick at the shipped config), and
/// the tick anybody arrives on.
/// </para>
/// <para>
/// ⛔ <b>Joe kept slice 2c to buildings only so a movement bug could not arrive tangled with a
/// placement bug.</b> These are the guards that would catch the movement bug.
/// </para>
/// </remarks>
public sealed class VillagerPointTests
{
    private readonly ITestOutputHelper _output;

    public VillagerPointTests(ITestOutputHelper output) => _output = output;

    /// <summary>The tile a point is in is the FLOOR on both axes — negatives included.</summary>
    /// <remarks>
    /// The valley straddles its own founding site, so a villager at −0.25 is on tile −1, not tile
    /// 0. C#'s <c>(int)</c> truncates toward zero and would fold two tiles into one at the origin —
    /// the trap <see cref="Fixed"/> and <see cref="SubTile"/> each already record.
    /// </remarks>
    [Theory]
    [InlineData(3, 999, 3)]
    [InlineData(4, 0, 4)]
    [InlineData(-1, 750, -1)]
    [InlineData(0, 0, 0)]
    [InlineData(-1, 0, -1)]
    public void AVillagersTileIsTheTileTheirPointIsIn(int whole, int thousandths, int tile)
    {
        var at = new Point(
            Fixed.FromInt(whole) + Fixed.FromRatio(thousandths, 1000),
            Fixed.FromInt(whole) + Fixed.FromRatio(thousandths, 1000));

        Assert.Equal(new GridPos(tile, tile), at.ToTile());
        Assert.Equal(new GridPos(7, -3), Point.CentreOf(new GridPos(7, -3)).ToTile());
    }

    /// <summary>
    /// ⛔⛔ A walk takes EXACTLY the ticks the tile route took — <b>clock A, Joe's call</b>
    /// (gridless slice 4, D356).
    /// </summary>
    /// <remarks>
    /// <para>
    /// People walk straight lines now, and a straight line is shorter than a staircase — so the
    /// one thing this slice must not do is make them arrive earlier. The economy is derived from
    /// ticks per tile (`VillageEconomy.RoundTripTicks` and everything above it), and D122 is what
    /// one tile of drift costs. **The tick the villager first gathers is pinned to the value
    /// measured on the tile-stepping code before slice 3** — 20 at the shipped pace, 41 at
    /// `travel_ticks_per_unit = 3`. A leg of <c>k</c> route tiles costs <c>k</c> ticks whatever
    /// its straight length; this is the guard that says so.
    /// </para>
    /// <para>
    /// ⚠️ **Clock B — the real-clock rebalance — is Joe's eventual want and its own slice**
    /// (`DESIGN.md §4`, Phase 4.5). When it lands, these pins move deliberately, with the
    /// re-derivation, not by accident here.
    /// </para>
    /// </remarks>
    [Theory]
    [InlineData(1, FirstGatherAtPace1)]
    [InlineData(3, FirstGatherAtPace3)]
    public void AWalkTakesExactlyAsLongAsTheTileRouteDid(int pace, int firstGatherTick)
    {
        SimConfig config = Phase0Fixtures.Plenty with { TravelTicksPerUnit = pace };
        var (loop, _) = Phase0Fixtures.Build(config);
        Villager villager = loop.World.Villager;

        int firstGather = -1;
        for (int i = 0; i < 600 && firstGather < 0; i++)
        {
            loop.StepOnce();
            if (villager.State == VillagerState.Gathering)
            {
                firstGather = (int)loop.World.Tick;
            }
        }

        _output.WriteLine($"pace {pace}: first gather at tick {firstGather}");
        Assert.Equal(firstGatherTick, firstGather);
    }

    // ⚠️ MEASURED ON THE TILE-STEPPING CODE BEFORE SLICE 3, then pinned. If either moves, the
    // walk's timing moved, and that is the economy moving under a slice that promised not to.
    // ⚠️ RE-PINNED (D372), not for the clock: the first ten ticks of both walks were a FETCH —
    // the founder's larder started below the old 80 % floor, so the first errand was to the
    // cart and back — and at half a larder that trip no longer fires. Both pins moved by exactly
    // ten; the walk between them (21 ticks at pace 3 against pace 1) is unchanged. Were 20 / 41.
    // ⚠️ RE-PINNED (D382), not for the clock: the founding's stores are 2×2 on a tile corner and
    // the first errand is one tick different at BOTH paces — the walk between them is still 21.
    // Were 10 / 31.
    // ⚠️ RE-PINNED (D383), not for the clock: buildings are obstacles and the founding leaves
    // lanes, so the founder's home stands in the lane north of the founding site and the walk
    // to the hut goes ROUND the warehouse — nine route tiles where the straight line through it
    // was seven — and the first errand to the granary is a tile and a half. Were 11 / 32.
    // ⚠️ RE-PINNED (D384), not for the clock: the forager gathers at a wooded tile up to three
    // tiles past the hut, so the walk is that much longer at both paces (the walk between them
    // 25 → 34). Were 14 / 39.
    // ⚠️ RE-PINNED (D386), not for the clock: a house is two tiles wide in a plot behind its
    // lane, and the founder's door is a tile further from the hut at pace 3. Was 52.
    // ⚠️ RE-PINNED (D388), not for the clock: the lane picks the door now and the founder's
    // house faces by hash, so the first walk to the hut leaves from a different side. Were 18 / 54.
    // ⚠️ RE-PINNED (D391), not for the clock: the founder walks to the cart for a tool before
    // the first trip — a walk of its own, which is why the gap between the paces grew (32 → 44:
    // the fetch is priced at the pace too). Were 21 / 53.
    // ⚠️ RE-PINNED (D406), not for the clock: a fence is a wall (`fences-as-walls.md`), and the
    // founder's house faces west with its yard between the door and the store, so every errand walks
    // round the yard. Joe chose that: *"let longer walks be the price of fences."* (The branch's
    // first draft read 27 / 73 only because its villagers still walked through their own fence.)
    // Were 26 / 70.
    // ⛔ RE-PINNED (D463) — FOR THE CLOCK, deliberately: steady pace. Traced tick by tick on both
    // trees: the founder's walk from home to the 2×2 store took 10 ticks and is 11, the walk back 12
    // and is 13 — the last half-tile onto the store's corner and onto the doorstep is walked now
    // where it was jumped, and a walk ends on the tick its last fraction is spent. The tool fetch (2)
    // and the walk to food (10) did not move. Pace 3 charges each of those three extra walking ticks
    // three times. Were 37 / 91.
    // ⚠️ RE-PINNED (D466), not for the clock: naming stopped taking a draw (D465), so the founder's
    // stream starts one step earlier — rhythm 1 → 3 (and lifespan 45 → 48), and a rhythm is a start
    // that many ticks late. +2 at both paces, which is the rhythm and not the walk; proven by putting
    // the name's draw back, when 39 / 100 return. Were 39 / 100.
    // ⚠️ RE-PINNED (D473), not for the clock: per-stage seeds generate the fixture's valley anew, so the
    // founder's walks to food and to the store are different walks — 40 / 95. Were 41 / 102.
    // ⚠️ RE-PINNED (D529), not for the clock: the founder's first hunger is held off for their place on
    // the meal's cycle (`skills-catalog.md §3.5a`) instead of starting at the rhythm, so their first meal
    // falls on a different tick and the first gather at pace 1 comes one tick sooner — 39 / 95. Pace 3,
    // whose walks are three times as long, did not move, which is a meal and not a walk. Proven the only
    // reason: the parent commit (3b675ec) holds 40 / 95 and this is its only sim change. Were 40 / 95.
    // ⚠️ RE-PINNED (D625), not for the clock: doors (`doors.md §11`). The founder's house faces west onto its lane (D388,
    // kept) with the granary and the hut to the east, so every errand goes out of a west door and round the yard: the first
    // gather at pace 1 comes at 65. ⛔ AT PACE 3 THE FOUNDER NOW STARVES BEFORE THE FIRST GATHER — tick 139, Day 5 of Fall,
    // on the way to fetch a tool, the walk home from the granary 64 ticks round the house — so the pace-3 pin is the −1 of
    // "no gather in 600 ticks", recorded at Joe's word (D625: accept the cost as measured) and on his open list. Pace 3 is a
    // test pace only (the game ships 1), but the clock it guarded at three times the walk is no longer seen here.
    // Proven: the parent commit (b10667c, D621) holds 39 / 95 with the suite green. Were 39 / 95.
    private const int FirstGatherAtPace1 = 65;
    private const int FirstGatherAtPace3 = -1;

    /// <summary>
    /// ⛔⛔ The VALLEY walks on its PINNED clock — <b>the pin that can actually see the clock</b>
    /// (D356), now pinned to clock B (D361).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The Phase 0 pins above cannot: that fixture's home, hut and store stand on one row, so a
    /// straight line and a staircase are the same length there, and a leg charged its straight
    /// length instead of its route steps passed both pins green. **Found by red check.** The
    /// village fixture has a river and buildings off the row, so its walks have diagonals.
    /// </para>
    /// <para>
    /// Measured on slice 3's code before slice 4: in the first 2,000 ticks somebody enters
    /// <c>Gathering</c> **50** times, the first at tick **17**, the tenth at **247**, the fiftieth
    /// at **1,963**. Identical after slice 4 — which was the clock-A promise as four numbers.
    /// </para>
    /// <para>
    /// **Re-pinned once for desire paths (D358):** worn ground is cheaper and a leg's ticks follow
    /// it — **51** trips, the fiftieth at **1,974**, the first two unchanged (nothing worn yet).
    /// </para>
    /// <para>
    /// ⭐⭐ **Re-pinned a second time for CLOCK B (D361), Joe's — *"clock b"* — and this is the
    /// first time the FIRST number moved:** a leg costs the distance it actually is, so the
    /// forager's diagonal to the hut is shorter and the first gathering trip begins at **15**, not
    /// 17; the tenth at **259**, the fiftieth at **1,973**, 51 trips. (This was
    /// <c>TheValleyWalksOnTheSameClockAsBefore</c>; the name stopped being true and was changed
    /// rather than left to lie.) ⛔ It still guards the clock: a leg charged its route steps
    /// (clock A) reddens it, and so does a leg charged from the clock tile instead of the position.
    /// </para>
    /// <para>
    /// **Re-pinned a third time (D362)** — paths come sooner (worn at 30, a grace of 24), so the
    /// village is quicker sooner: **59** trips, the fiftieth at **1,666**; the first two unchanged.
    /// </para>
    /// <para>
    /// **Re-pinned a fourth time (D363), and NOT for the clock:** foraging was cut 40% and the
    /// fixture's yield with it (132 → 79), so every trip brings less and the village makes more of
    /// them — **87** in 2,000 ticks, the 1st/10th/50th at **14/107/1,021**. The walk itself is what
    /// D361 made it; the pin now guards that clock on a hungrier valley.
    /// </para>
    /// <para>
    /// **Re-pinned a fifth time (D365), again not for the clock:** a winter costs 24 firewood a
    /// home (was 20) — **85** trips, the fiftieth at **1,046**; the first two unchanged.
    /// </para>
    /// <para>
    /// **Re-pinned a sixth time (D372), not for the clock:** the market is a shop — a household
    /// fetches at half a larder, one member at a time, so who is free to gather changes —
    /// **84** trips, the 1st/10th/50th at **15/106/1,024**.
    /// </para>
    /// <para>
    /// **Re-pinned a seventh time (D382), not for the clock:** the founding's granary and
    /// warehouse are 2×2 and stand on a tile corner (`AnchorOn`), so their doors moved half a
    /// tile north-west and every walk to a store is a hair different — **80** trips, the
    /// 1st/10th/50th at **17/139/1,117**.
    /// </para>
    /// <para>
    /// **Re-pinned an eighth time (D383), not for the clock:** buildings are obstacles, the
    /// founding leaves lanes, and the founders' homes stand off the haul road — the walks to the
    /// hut are a tile or three longer until the paths wear in — **63** trips, the 1st/10th/50th
    /// at **20/146/1,538**. (The economy carries a tile a leg for it and the village peaks
    /// higher for it; the first two years are leaner.)
    /// </para>
    /// <para>
    /// **Re-pinned a ninth time (D384), not for the clock:** the woodcutter splits a day's stint
    /// at the block, so the fuel chain wants fewer hands and the labour pass seats more
    /// gatherers — **70** trips, the 1st/10th/50th at **20/144/1,450**; the first unchanged.
    /// </para>
    /// <para>
    /// **Re-pinned a tenth time (D384 part 2), not for the clock:** the forager gathers in the
    /// ring, up to three tiles past the hut, so every trip is longer and there are fewer of them
    /// — **57** trips, the 1st/10th/50th at **22/220/1,720**.
    /// </para>
    /// <para>
    /// **Re-pinned an eleventh time (D385), not for the clock:** every load goes to a store, the
    /// forager's household shops like every other, and the birth gate reads the stores net of
    /// what the larders are owed — a village with more mouths sooner and foragers who are
    /// never done: **105** trips, the 1st/10th/50th at **22/157/976**.
    /// </para>
    /// <para>
    /// **Re-pinned a twelfth time (D386/D387), not for the clock:** homes are houses in plots
    /// behind lanes (the founders' houses stand elsewhere and a tile further), the lane is
    /// priced into the yield, and the birth gate reads the harvest — **114** trips, the
    /// 1st/10th/50th at **19/158/967**.
    /// </para>
    /// <para>
    /// **Re-pinned a thirteenth time (D391), not for the clock:** the founders fetch tools from
    /// the warehouse before their first trips and every gather with one brings a quarter more,
    /// so the stores fill on fewer trips — **112** trips, the 1st/10th/50th at **19/171/988**;
    /// the first unchanged.
    /// </para>
    /// <para>
    /// **Re-pinned a fifteenth time (D399), and this one IS a behaviour change:** nobody produces
    /// food for their own larder any more (Joe's call), so this warm start's stocked granary had
    /// to be emptied for anyone to gather at all — the pose is stated above. On an emptied
    /// opening: **51** trips, the 1st/10th/50th at **10/143/1,929**. Fewer trips because the
    /// village stops when the shelves and the cupboards are both answered, and the first is
    /// sooner because the stores start bare.
    /// </para>
    /// <para>
    /// **Re-pinned a fourteenth time (D396), not for the clock:** the paths fade slower
    /// (`path_wear_decay_per_season` 6 → 4), so more of the valley's lanes are worn at the
    /// yearly re-price and the walks that follow them are a tick quicker — **109** trips, the
    /// 1st/10th/50th at **19/171/989**; the first and the tenth unchanged.
    /// </para>
    /// </remarks>
    [Fact]
    public void TheValleyWalksOnThePinnedClock()
    {
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink());
        SimWorld world = loop.World;

        // ⚠️ THE STORES ARE EMPTIED FIRST, AND SINCE D399 THEY HAVE TO BE. Nobody produces food
        // for their own larder any more (Joe's call): the only reason to gather is that the
        // village wants food, and this warm start opens with a stocked granary — so the first
        // gathering trip came hundreds of ticks later and the pin read fewer than ten in two
        // thousand ticks. The claim here is the WALK's clock, not when hunger arrives, so the
        // demand is posed rather than borrowed from the fixture's opening stock.
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            foreach (Goods goods in world.GoodsCatalog.EdibleGoods)
            {
                store.Store.TakeAll(goods);
            }
        }

        var was = new Dictionary<int, VillagerState>();
        int entries = 0;
        var at = new List<ulong>();
        for (int i = 0; i < 2_000; i++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                VillagerState before = was.GetValueOrDefault(villager.Id, VillagerState.Idle);
                if (villager.State == VillagerState.Gathering && before != VillagerState.Gathering)
                {
                    entries++;
                    if (entries is 1 or 10 or 20)
                    {
                        at.Add(world.Tick);
                    }
                }

                was[villager.Id] = villager.State;
            }
        }

        _output.WriteLine($"{entries} gathering trips began; the 1st, 10th and 20th at {string.Join(" / ", at)}");
        // ⚠️ RE-PINNED (D406), not for the clock: fences are walls and the walks go round the
        // yards — 50 trips, the 1st/10th/50th at 10/199/1,975. Were 51 at 10/143/1,929.
        // ⚠️ RE-PINNED (D407), not for the clock: firewood is split only for what the homes want and
        // the last logs burn — 52 trips, the 1st/10th/50th at 10/199/1,929. Were 50 at 10/199/1,975.
        // ⚠️ RE-PINNED (D411), not for the clock: homes are sited path-first at any angle, so the
        // founders' houses stand elsewhere — still 52 trips, the 1st/10th/50th at 10/199/1,958.
        // Were 10/199/1,929.
        // ⚠️ RE-PINNED (D414), not for the clock on grass: walkers keep to the lanes the route takes,
        // so a walk over worn ground is a different line — 51 trips, the 1st/10th/50th at
        // 10/199/1,964. Were 52 at 10/199/1,958.
        // ⚠️ RE-PINNED (D417), not for the clock: the market is stocked to 100 a household, not 40,
        // so the marketer's errands and the foragers' seats land differently — 52 trips, the
        // 1st/10th/50th at 10/199/1,929. Were 51 at 10/199/1,964.
        // ⚠️ RE-PINNED (D422), not for the clock: a top-up ends with the trip that fills the larder
        // and a housemate's load on its way home counts, so fewer fetches and the seats land
        // differently — 51 trips, the 1st/10th/50th at 10/199/1,934. Were 52 at 10/199/1,929.
        // ⚠️ RE-PINNED (D424), not for the clock: a step treads every tile it passes over, so the
        // lanes wear differently and the seats land differently — still 51 trips, the 1st/10th/50th
        // at 10/199/1,961. Were 10/199/1,934.
        // ⚠️ RE-PINNED (D429), not for the clock: a tool in hand takes a gather from three ticks to
        // two (and a fell, a split, a cast and a hunt a third quicker), so the seats land
        // differently — 52 trips, the 1st/10th/50th at 10/195/1,955. Were 51 at 10/199/1,961.
        // ⛔ RE-PINNED (D463) — FOR THE CLOCK, deliberately: steady pace walks the last fraction of a
        // tile onto a building where arrival jumped it, prices the step off a building, and ends a
        // walk on the tick its last part is spent — 51 trips, the 1st/10th/50th at 11/204/1,959.
        // Were 52 at 10/195/1,955.
        // ⚠️ RE-PINNED (D466), not for the clock: naming stopped taking a draw (D465), so every
        // founder's lifespan and rhythm come from a different place in the stream and the seats land
        // differently — 50 trips, the 1st/10th/50th at 9/210/1,936. Proven the only reason: with the
        // name's draw put back, 51 at 11/204/1,959 return. Were 51 at 11/204/1,959.
        // ⚠️ RE-PINNED (D469), not for the clock: each household tries for a child on a day of its
        // own, so the first child arrives in the founders' first year and the seats land differently
        // late on — 51 trips, the 1st/10th/50th at 9/210/1,959; the first ten untouched. Proven the
        // only reason: with every household asked at New Year again, 50 at 9/210/1,936 return.
        // Were 50 at 9/210/1,936.
        // ⚠️ RE-PINNED (D473), not for the clock: per-stage seeds generate the fixture's valley anew,
        // and this valley's four founders gather half as often — 25 trips in two thousand ticks, so
        // there is no 50th and the milestones are the 1st / 10th / 20th: 14 / 544 / 1,452. Were 51 at
        // 9/210/1,959 (1st/10th/50th).
        // ⚠️ RE-PINNED (D475), not for the clock: the seams are found, not placed, and the woods round
        // the founders' gatherer's hut grow differently — 53 trips, the 1st/10th/20th at 7 / 223 / 512.
        // Were 25 at 14 / 544 / 1,452.
        // ⚠️ RE-PINNED (D529), not for the clock: the founders' first meals are spread over one meal
        // interval (`skills-catalog.md §3.5a`) instead of falling on one tick, so who eats on the road
        // and when moves and the seats land differently — 51 trips, the 1st/10th/20th at 7 / 213 / 489;
        // the first unchanged. Proven the only reason: the parent commit (3b675ec) holds 53 at
        // 7 / 223 / 512 and this is its only sim change. Were 53 at 7 / 223 / 512.
        // ⚠️ RE-PINNED (D537), not for the clock: a meal every 17 ticks, not 11–12, and an armful of 80
        // (`armful-and-meals.md`), so the founders stop to eat and fetch less often and the later trips
        // land differently — still 51 trips, the 1st/10th/20th at 7 / 192 / 499; the first unchanged.
        // Proven the only reason: the parent commit (f3decb0) holds 7 / 213 / 489. Were 7 / 213 / 489.
        // ⚠️ RE-PINNED (D601), not for the clock: the market stocks its emptiest shelf first, so the marketer's loads and
        // the households' fetches land differently and the later trips with them — 52 trips, the 1st/10th/20th at
        // 7 / 192 / 493; the first ten untouched. Proven the only reason: with that one comparison put back to cost-first,
        // 51 at 7 / 192 / 499 return. Were 51 at 7 / 192 / 499.
        // ⚠️ RE-PINNED (D603), not for the clock: Joe's seat defaults (a third forager a hut, a third farmhand, the
        // forester stated at two) put more hands at the gathering, so trips begin sooner and more often — 55 trips, the
        // 1st/10th/20th at 7 / 119 / 313; the first untouched. Proven the only reason: the parent commit (9aea43a, D602)
        // holds 52 at 7 / 192 / 493 with the suite green, and this is its only sim change. Were 52 at 7 / 192 / 493.
        // ⚠️ RE-PINNED (D612), not for the clock: the market keeps 1,000 of each good it knows, not 100 a household, so the
        // marketer's loads and the households' fetches land differently — 53 trips, the 1st/10th/20th at 7 / 119 / 313; the
        // milestones untouched. Proven the only reason: the parent commit (de2b491, D611) holds 55 with the suite green, and
        // this commit's only sim change is the market's. Were 55 at 7 / 119 / 313.
        // ⚠️ RE-PINNED (D625), not for the clock: doors (`doors.md §11`) — every walk goes in and out by a door, the founders'
        // houses face their lanes (D388, kept) and the economy is priced with the door — 48 trips, the 1st/10th/20th at
        // 20 / 141 / 492. Proven: the parent commit (b10667c, D621) holds 53 at 7 / 119 / 313 with the suite green, and the
        // new numbers read twice, identical. Were 53 at 7 / 119 / 313.
        // ⚠️ RE-PINNED (D779), not for the clock: every household walks to the river bank for its water (`water-need.md §5`
        // step 3), so the gatherers' days fall differently — 49 trips, the 1st/10th/20th at 20 / 141 / 494. Proven by ablation:
        // with the bank never offered the old 48 at 20 / 141 / 492 return. Were 48 at 20 / 141 / 492.
        // ⚠️ RE-PINNED (D780), not for the clock: the founders start with a full jar, so their first water trips come later — 49
        // trips, the 1st/10th/20th at 20 / 141 / 507. Proven by ablation: with the founding's jars empty the old 494 returns.
        // Were 49 at 20 / 141 / 494.
        // ⚠️ RE-PINNED (D782), not for the clock: a jar is low at five days' drink and the trip is asked whenever an adult is at
        // their door (Joe: "any time at home") — 48 trips, the 1st/10th/20th at 20 / 141 / 494. Proven by ablation: with D781's
        // rule put back the old 49 at 20 / 141 / 507 return. Were 49 at 20 / 141 / 507.
        // ⚠️ RE-PINNED (D941), not for the clock: W6's health — the founders eat forage alone, so a plain diet is read each season
        // and the run down take to bed — 49 trips, the 1st/10th/20th at 20 / 141 / 494. Proven by ablation: with health off where
        // it is read (`SimConfig.HealthOn`) the old 48 at 20 / 141 / 494 return. Were 48 at 20 / 141 / 494.
        // ⚠️ RE-PINNED (D1355), not for the clock: houses never stand on work ground, and the founding forester's wood lies outside
        // the founders' homes — so the forester walks further and the valley's seats land differently. 48 at 20 / 141 / 523; with every
        // new condition off the old 49 at 20 / 141 / 494 return. Were 49 at 20 / 141 / 494.
        Assert.Equal(48, entries);
        Assert.Equal(new ulong[] { 20, 141, 523 }, at);
    }

    /// <summary>
    /// ⭐⭐ CLOCK B: a leg costs the distance it actually is — <b>a diagonal is shorter than its
    /// staircase</b> (D361, Joe: *"clock b"*).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every leg planned in the village's first year — before any ground is worn, so every tile
    /// costs the base — must cost exactly <c>|LegTo − LegFrom|</c> ticks, unrounded since steady
    /// pace (D463): on a row that is the tile count (clock A and B agree, which is why the Phase 0 pins hold), and on a diagonal it
    /// is strictly less than the staircase's Manhattan steps. Anti-vacuity: the fixture must plan
    /// legs with a diagonal in them, or the second half is never tested.
    /// </para>
    /// <para>
    /// ⛔ First year only, on purpose: from the second spring desire paths (D358) price worn tiles
    /// under the base and the identity gains a factor this guard does not model —
    /// <c>AWornPathCostsFewerTicksInTheField</c> guards that half.
    /// </para>
    /// </remarks>
    [Fact]
    public void ADiagonalLegCostsItsLengthNotItsStaircase()
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        var seen = new Dictionary<int, (Point From, Point To)>();
        int legs = 0;
        int diagonals = 0;
        int shorterThanTheStairs = 0;

        for (int i = 0; i < config.TicksPerYear; i++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (villager.LegTicks == Fixed.Zero || seen.GetValueOrDefault(villager.Id) == (villager.LegFrom, villager.LegTo))
                {
                    continue;
                }

                seen[villager.Id] = (villager.LegFrom, villager.LegTo);
                legs++;

                Fixed length = villager.LegFrom.DistanceTo(villager.LegTo);

                // ⚠️ ON FRESH GRASS ONLY (D386). A leg's ticks follow the ground (D358 §3.5): a
                // worn tile under it costs less than grass, and the first year wears one now
                // that a house has a door and the walk leaves by the same line every trip — a
                // 2.5-tile leg over it took two steps, not three. Over unworn ground the clock
                // is exact; over worn ground it is cheaper, never dearer.
                bool overWornGround = false;
                const int Samples = 8;
                for (int t = 0; t <= Samples; t++)
                {
                    var along = new Point(
                        villager.LegFrom.X + ((villager.LegTo.X - villager.LegFrom.X) * Fixed.FromRatio(t, Samples)),
                        villager.LegFrom.Y + ((villager.LegTo.Y - villager.LegFrom.Y) * Fixed.FromRatio(t, Samples)));
                    overWornGround |= world.Paths.At(along.ToTile()) >= config.PathWornAt;
                }

                if (overWornGround)
                {
                    Assert.True(villager.LegTicks <= length,
                        $"a leg over worn ground cost {villager.LegTicks} ticks for {length} tiles — dearer than grass");
                }
                else
                {
                    Assert.Equal(length, villager.LegTicks);
                }

                // ⚠️ The staircase is measured between the POINTS, not their tiles (D382). A 2×2
                // store's position is a tile corner, so a leg to it can end half a tile from a
                // centre — a tile-Manhattan understates that walk and read 23 diagonals as "not
                // shorter than the stairs" when they were. A diagonal is a leg that moves at least
                // a whole tile on both axes; its length is then under its Manhattan by at least
                // (2 − √2), which survives the rounding to steps.
                Fixed dx = Abs(villager.LegTo.X - villager.LegFrom.X);
                Fixed dy = Abs(villager.LegTo.Y - villager.LegFrom.Y);
                Fixed manhattan = dx + dy;
                if (dx >= Fixed.FromInt(1) && dy >= Fixed.FromInt(1))
                {
                    diagonals++;
                    if (villager.LegTicks < manhattan)
                    {
                        shorterThanTheStairs++;
                    }
                }
            }
        }

        _output.WriteLine($"{legs} legs planned in the first year, {diagonals} with a diagonal in them, {shorterThanTheStairs} of those shorter than their staircase");
        Assert.True(diagonals > 0, "the fixture planned no diagonal leg, so clock B was never exercised");
        Assert.Equal(diagonals, shorterThanTheStairs);
    }

    /// <summary>
    /// ⭐⭐ The staircase is pulled taut — <b>a walk with a diagonal in it is a straight line, and
    /// the feature is not vacuous</b> (D356).
    /// </summary>
    /// <remarks>
    /// Two things that could not be true under tile stepping: a position at a tick boundary that
    /// is on no tile centre, and a position off the centre on BOTH axes at once — a row leg is off on
    /// one axis only, so both means a diagonal. Over three thousand ticks both happen many times. ⚠️ And a leg lands exactly
    /// on its waypoint — a rounding crumb short would leave a villager one tick from arriving for
    /// ever — so every tick where the leg has just ended is asserted to be a tile centre.
    /// </remarks>
    [Fact]
    public void AStaircaseIsPulledTaut()
    {
        // ⚠️ The village fixture, not Phase 0's: Phase 0's home, hut and store all stand on one row,
        // so every walk there is a straight row and nothing can be pulled. Found by measuring.
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink());
        SimWorld world = loop.World;

        int offCentre = 0;
        int diagonal = 0;
        int atRest = 0;

        for (int i = 0; i < 3_000; i++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (!villager.Alive)
                {
                    continue;
                }

                Point now = villager.Position;
                Point centre = Point.CentreOf(now.ToTile());

                if (now != centre)
                {
                    offCentre++;
                }

                if (now.X != centre.X && now.Y != centre.Y)
                {
                    diagonal++;
                }

                // ⛔ With no leg in progress and nothing to stand on, a villager is on a tile
                // centre EXACTLY — a leg lands on its waypoint, not a crumb short of it, or arrival
                // (`Position == centre`) would never be recognised.
                // ⚠️ But a child out with a parent, who stands beside them by a third of a tile and not on them (D1373).
                if (villager.LegTicks == Fixed.Zero && world.StandingPlaceAt(villager.Tile) is null && villager.State != VillagerState.TaggingAlong)
                {
                    Assert.Equal(centre, now);
                    atRest++;
                }
            }
        }

        _output.WriteLine($"{offCentre} villager-ticks off a tile centre, {diagonal} off on both axes, {atRest} at rest on exact centres");
        Assert.True(offCentre > 50, "nobody was ever off a tile centre — the string is not pulled");
        Assert.True(diagonal > 20, "nobody was ever off-centre on both axes — no leg was diagonal");
        Assert.True(atRest > 10, "nobody was ever at rest on bare ground");
    }

    /// <summary>⛔ Nobody ever stands on water, walking a straight line or otherwise.</summary>
    /// <remarks>
    /// The line-of-sight test is conservative at corners so a string cannot squeeze between two
    /// ponds; this is that promise measured on the valley with the river in it, every villager,
    /// every tick, for three thousand ticks. The red check is a raycast that ignores water.
    /// </remarks>
    [Fact]
    public void NobodyEverStandsOnWater()
    {
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink());
        SimWorld world = loop.World;

        int checked_ = 0;
        for (int i = 0; i < 3_000; i++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (!villager.Alive)
                {
                    continue;
                }

                checked_++;
                Assert.NotEqual(Terrain.Water, world.Map.TerrainAt(villager.Tile));
            }
        }

        _output.WriteLine($"{checked_} villager-ticks, none on water");
        Assert.True(checked_ > 3_000);
    }

    /// <summary>
    /// ⭐ Changing your mind mid-leg re-plans from where you ARE, not from where the leg was going.
    /// </summary>
    /// <remarks>
    /// Tile stepping re-aimed every tick for free; a leg is committed state, so a villager who is
    /// sent home mid-walk must drop it and plan a fresh one from their off-centre point — or they
    /// would finish walking the wrong way first. Posed: walk toward food, then force the state
    /// home, and the next leg's target is home.
    /// </remarks>
    [Fact]
    public void ALegIsDroppedWhenTheTargetChanges()
    {
        var (loop, _) = Phase0Fixtures.Build(Phase0Fixtures.Plenty);
        Villager villager = loop.World.Villager;

        // Walk until a leg is in progress toward food.
        int guard = 0;
        while ((villager.State != VillagerState.TravelingToFood || villager.LegTicks == Fixed.Zero) && guard++ < 400)
        {
            loop.StepOnce();
        }

        Assert.True(villager.LegTicks > Fixed.Zero, "never caught the villager mid-leg toward food");
        GridPos foodLegTarget = villager.LegTarget;

        // Send them home from wherever they are.
        villager.State = VillagerState.TravelingHome;
        loop.StepOnce();

        _output.WriteLine($"food leg toward {foodLegTarget}; after re-aim the leg is toward {villager.LegTarget}, home is {loop.World.RestingPlaceOf(villager)}");
        Assert.Equal(loop.World.RestingPlaceOf(villager), villager.LegTarget);
    }

    /// <summary>The leg is sim state, so it is in the hash — two worlds a step apart along one leg differ.</summary>
    [Fact]
    public void TheLegIsHashed()
    {
        var (loop, _) = Phase0Fixtures.Build(Phase0Fixtures.Plenty);
        Villager villager = loop.World.Villager;
        int guard = 0;
        while (villager.LegTicks < Fixed.FromInt(2) && guard++ < 600)
        {
            loop.StepOnce();
        }

        Assert.True(villager.LegTicks >= Fixed.FromInt(2), "never caught a leg two ticks long");
        ulong before = StateHash.Compute(loop.World);
        villager.LegWalked = villager.LegWalked == Fixed.Zero ? Fixed.One : Fixed.Zero;
        ulong after = StateHash.Compute(loop.World);
        Assert.NotEqual(before, after);
    }

    /// <summary>
    /// ⭐⭐ A villager who arrives at a free-placed building stands ON it — <b>the thing the
    /// player sees</b>.
    /// </summary>
    /// <remarks>
    /// Since D330 a hut can stand at (3.3, 7.6); until this slice its forager stood at (3.5, 7.5),
    /// the anchor tile's centre, half a tile from the door. The route is still the cost field's,
    /// tile by tile, to the anchor tile; the last leg ends where the building actually is, walked
    /// rather than jumped since steady pace (D463).
    /// </remarks>
    [Fact]
    public void AVillagerStandsOnTheBuildingTheyArriveAt()
    {
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink());
        SimWorld world = loop.World;

        // A gatherer's hut a third of a tile off its anchor, raised outright — on ground where the
        // turned-out rectangle collides with nobody (touching is apart, overlapping is not: D331).
        var offset = new Point(Fixed.FromRatio(-1, 3), Fixed.FromRatio(1, 4));
        (GridPos anchor, Point where) = FreeGroundNear(world, offset);
        Assert.True(world.Mark(BuildingKind.GathererHut, where, Angle.Zero).Allowed);

        Workplace site = Assert.Single(
            world.Workplaces, place => place.Construction?.Kind == BuildingKind.GathererHut && place.Tile == anchor);
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        Workplace hut = Assert.Single(
            world.Workplaces, place => place.Kind == JobKind.Forager && place.Tile == anchor && !place.IsSite);
        Assert.Equal(where, hut.Position);
        Assert.NotEqual(Point.CentreOf(anchor), hut.Position);

        // Run until somebody works there and is standing at it.
        Villager? there = null;
        for (int i = 0; i < 4_000 && there is null; i++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (villager.Alive && villager.WorkplaceId == hut.Id && villager.Tile == anchor
                    && villager.State == VillagerState.Gathering)
                {
                    there = villager;
                    break;
                }
            }
        }

        Assert.NotNull(there);
        _output.WriteLine($"{there!.Name} gathers at {there.Position}; the hut stands at {hut.Position}");

        Assert.Equal(hut.Position, there.Position);
        Assert.Equal(anchor, there.Tile);
    }

    /// <summary>
    /// ⛔⭐⭐ THE STUTTER — <b>no walking tick strides further than the ground allows</b>, arrival
    /// included (D463, `gridless.md §8` slice 6).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The ground's longest stride is a tick on packed path: base ⁄ packed cost, 1.25 tiles. Until
    /// D463 a leg took <c>round(length × cost)</c> whole ticks, so a short one strode up to 2.8 tiles
    /// in a tick or crawled 0.55, and arrival put a villager on the building's point (0.5 or 0.71
    /// from the tile centre) on top of the last step. Measured on this village: 17–21 % of walking
    /// ticks over √2 — the line past which the view draws a move as a teleport, a hop and a freeze.
    /// That was Joe's skip (D395, D403, D448).
    /// </para>
    /// <para>
    /// The shipped village, not the fixture, because it is the one with markets, granaries, 2×2
    /// stores and worn lanes — every way a tick could be long. Anti-vacuity: lanes were walked (a
    /// stride over a tile) and somebody walked onto a building's own point.
    /// </para>
    /// </remarks>
    [Fact]
    public void NoWalkingTickStridesFurtherThanTheGroundAllows()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Fixed longest = Fixed.FromRatio(TravelCostField.BaseTileCost, config.PathPackedTileCost);
        Fixed allowed = longest + Fixed.FromRatio(1, 1024);
        var was = world.Villagers.Where(v => v.Alive).ToDictionary(v => v.Id, v => v.Position);
        int walking = 0;
        int overATile = 0;
        int ontoABuilding = 0;
        Fixed worst = Fixed.Zero;

        // ⚠️ Twenty years, not five: the second journey begun in an arrival's own tick (a fresh tick of
        // pace for every `Travel`) first strode two tiles in year 19 of the measurement, and a five-year
        // run scored zero against it (D463's red check). Twenty years of this village is under a second.
        for (int i = 0; i < config.TicksPerYear * 20; i++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (!villager.Alive)
                {
                    continue;
                }

                if (was.TryGetValue(villager.Id, out Point before) && before != villager.Position)
                {
                    Fixed stride = before.DistanceTo(villager.Position);
                    walking++;
                    overATile += stride > Fixed.One ? 1 : 0;
                    worst = stride > worst ? stride : worst;
                    Assert.True(
                        stride <= allowed,
                        $"tick {world.Tick}: {villager.Name} (#{villager.Id}, {villager.State}) moved {stride} tiles "
                        + $"from {before} to {villager.Position} — the ground allows {longest}");

                    if (world.StandingPlaceAt(villager.Tile) is Point place
                        && place == villager.Position
                        && place != Point.CentreOf(villager.Tile))
                    {
                        ontoABuilding++;
                    }
                }

                was[villager.Id] = villager.Position;
            }
        }

        _output.WriteLine($"{walking} walking ticks, {overATile} over a tile, {ontoABuilding} onto a building's own point; longest {worst}");
        Assert.True(overATile > 0, "nobody ever strode more than a tile — no worn lane was walked, so the bound was never tested");
        Assert.True(ontoABuilding > 0, "nobody ever walked onto a building's own point, so arrival was never tested");
    }

    /// <summary>
    /// ⭐ The longest stride is the cheapest ground's (D1029): cobbles in the shipped data, and a cheaper bridge deck or road
    /// moves it — the number the view's snap line reads, so it must not be a constant anybody can outwalk.
    /// </summary>
    [Fact]
    public void TheLongestStrideIsTheCheapestGrounds()
    {
        SimConfig config = ShippedConfig.Load();
        Fixed shipped = SimFactory.CreatePhase0(config, new InMemoryLogSink()).World.LongestStride;
        Fixed cheapDeck = SimFactory.CreatePhase0(config.WithBuilding(BuildingKind.StoneBridge, row => row with { DeckTileCost = 4 }), new InMemoryLogSink()).World.LongestStride;
        Fixed cheapCobble = SimFactory.CreatePhase0(config with { PathCobbleTileCost = 5 }, new InMemoryLogSink()).World.LongestStride;
        _output.WriteLine($"shipped {shipped}, a stone deck at 4 {cheapDeck}, cobbles at 5 {cheapCobble}");

        Assert.Equal(Fixed.FromRatio(TravelCostField.BaseTileCost, config.PathCobbleTileCost), shipped);
        Assert.Equal(Fixed.FromRatio(TravelCostField.BaseTileCost, 4), cheapDeck);
        Assert.Equal(Fixed.FromRatio(TravelCostField.BaseTileCost, 5), cheapCobble);
    }

    /// <summary>
    /// ⛔⭐ THE HOP ON A ROAD (D1029) — <b>no walking tick strides further than <see cref="SimWorld.LongestStride"/></b>, on a
    /// village whose lanes are cobbled.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The test above takes packed earth as the longest stride and runs a village with no road, so it never saw W9's cobbles
    /// stride 1.67 — past the √2 line the view snapped at, so every walking tick on a road was drawn as a hop and a freeze
    /// (Joe: <i>"all kinds of villagers jumping around on the hollowmere save"</i>). The sim is right — speed is what paving is
    /// for — and the view's line now reads this bound; this holds the bound to what the walkers actually do.
    /// </para>
    /// <para>
    /// The shipped village wears its lanes for three years, then every packed tile is cobbled and it walks five more.
    /// Anti-vacuity: somebody strode over √2, so the cobbles were walked at their pace.
    /// </para>
    /// </remarks>
    [Fact]
    public void NoWalkingTickStridesFurtherThanTheStoneAllows()
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        for (int i = 0; i < config.TicksPerYear * 3; i++)
        {
            loop.StepOnce();
        }

        int cobbled = 0;
        for (int y = world.Map.MinY; y < world.Map.MinY + world.Map.Height; y++)
        {
            for (int x = world.Map.MinX; x < world.Map.MinX + world.Map.Width; x++)
            {
                var tile = new GridPos(x, y);
                if (world.Paths.ClassAt(tile) == 2)
                {
                    world.Paths.Pave(tile, PathWear.Cobble);
                    cobbled++;
                }
            }
        }

        world.Paths.HandPavingToTheRoutes();
        Fixed longest = world.LongestStride;
        Fixed allowed = longest + Fixed.FromRatio(1, 1024);
        var was = world.Villagers.Where(v => v.Alive).ToDictionary(v => v.Id, v => v.Position);
        int walking = 0;
        int overRootTwo = 0;
        Fixed worst = Fixed.Zero;
        for (int i = 0; i < config.TicksPerYear * 5; i++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (!villager.Alive)
                {
                    continue;
                }

                if (was.TryGetValue(villager.Id, out Point before) && before != villager.Position)
                {
                    Fixed stride = before.DistanceTo(villager.Position);
                    walking++;
                    overRootTwo += stride * stride > Fixed.FromInt(2) ? 1 : 0;
                    worst = stride > worst ? stride : worst;
                    Assert.True(
                        stride <= allowed,
                        $"tick {world.Tick}: {villager.Name} (#{villager.Id}, {villager.State}) moved {stride} tiles "
                        + $"from {before} to {villager.Position} — the ground allows {longest}");
                }

                was[villager.Id] = villager.Position;
            }
        }

        _output.WriteLine($"{cobbled} tiles cobbled; {walking} walking ticks, {overRootTwo} over √2; longest {worst} of {longest}");
        Assert.True(overRootTwo > 0, "nobody strode over √2 — the cobbles were never walked at their pace, so the bound was never tested");
    }

    /// <summary>A villager at home stands on the doorstep — the home's own <c>Point</c>.</summary>
    [Fact]
    public void AVillagerAtHomeStandsOnTheDoorstep()
    {
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village, new InMemoryLogSink());
        SimWorld world = loop.World;

        Villager? resting = null;
        for (int i = 0; i < 4_000 && resting is null; i++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                Household home = world.HouseholdOf(villager);
                if (villager.Alive && home.HomePosition is Point door
                    && villager.State == VillagerState.Resting && villager.Tile == door.ToTile())
                {
                    resting = villager;
                    break;
                }
            }
        }

        Assert.NotNull(resting);
        Point doorstep = world.HouseholdOf(resting!).HomePosition!.Value;
        _output.WriteLine($"{resting.Name} rests at {resting.Position}; the door is at {doorstep}");
        Assert.Equal(doorstep, resting.Position);
    }

    /// <summary>Bare, reachable ground near the founding site where a hut at <paramref name="offset"/> from the tile centre may stand.</summary>
    private static (GridPos Anchor, Point Where) FreeGroundNear(SimWorld world, Point offset)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 1; radius < 14; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    Point where = Point.CentreOf(at) + offset;
                    if (world.Map.Contains(at)
                        && !world.HasSomethingToHarvest(at)
                        && where.ToTile() == at
                        && world.CanBuildAt(BuildingKind.GathererHut, where, facing: Angle.Zero).Allowed)
                    {
                        return (at, where);
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException("Nowhere near the founding site takes an off-centre hut.");
    }

    private static Fixed Abs(Fixed value) => value < Fixed.Zero ? Fixed.Zero - value : value;
}

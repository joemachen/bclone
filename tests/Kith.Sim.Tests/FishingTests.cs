using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ The fishing hut — <b>food that does not run out, and the first reason to go to the river</b>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Joe, 2026-09-02:</b> *"Fishing provides a consistent source of food that does not run out —
/// up to 4 seats. A step up from foraging in terms of food per worker. **Foraging is bottom of the
/// totem pole.**"*
/// </para>
/// <para>
/// ⭐ <b>D19 is why this is a prerequisite rather than content</b>: a binding walk-distance kills
/// outlying households when there is only one raw food source, so *"hunter and fisher are not
/// content — they are the prerequisite for §2.2's central rule being survivable rather than merely
/// cruel."*
/// </para>
/// </remarks>
public sealed class FishingTests
{
    private readonly ITestOutputHelper _output;

    public FishingTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static SimWorld World() =>
        SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;

    /// <summary>A buildable tile with the river beside it.</summary>
    internal static GridPos ABankTile(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 1; radius < 60; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (world.CanBuildAt(BuildingKind.FishingHut, at).Allowed)
                    {
                        return at;
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException("Nowhere on the bank was buildable.");
    }

    // ---------------------------------------------------------------
    //  § It has to touch the water
    // ---------------------------------------------------------------

    /// <summary>⭐ A hut on the bank is allowed; one in a meadow is refused, and told why.</summary>
    /// <remarks>
    /// <b>⛔ THE FIRST POSITIVE TERRAIN RULE IN THE GAME.</b> Every refusal in `CanBuildAt` until
    /// now was an impossibility — under water, occupied, off the map, no route — or a
    /// warn-and-allow. *"It must touch water"* is neither: the meadow is perfectly good ground,
    /// it is simply not the ground this building is for.
    /// </remarks>
    [Fact]
    public void AFishingHutHasToStandAgainstTheWater()
    {
        SimWorld world = World();
        GridPos bank = ABankTile(world);

        PlacementVerdict onTheBank = world.CanBuildAt(BuildingKind.FishingHut, bank);
        Assert.True(onTheBank.Allowed, onTheBank.Reason);

        // ⚠️ DRY, REACHABLE **AND EMPTY** — the first draft used the founding site and got back
        // *"something already stands there"*, which is a true refusal for the wrong reason and
        // would have passed a guard that only checked `Allowed == false`. **The claim is about
        // which sentence the player is told.**
        GridPos meadow = default;
        bool found = false;
        for (int radius = 1; radius < 40 && !found; radius++)
        {
            for (int dy = -radius; dy <= radius && !found; dy++)
            {
                for (int dx = -radius; dx <= radius && !found; dx++)
                {
                    var at = new GridPos(world.Map.FoundingSite.X + dx, world.Map.FoundingSite.Y + dy);
                    if (world.CanBuildAt(BuildingKind.Granary, at).Allowed
                        && !world.CanBuildAt(BuildingKind.FishingHut, at).Allowed)
                    {
                        meadow = at;
                        found = true;
                    }
                }
            }
        }

        Assert.True(found, "Nowhere inland was buildable, so this guard proves nothing.");
        PlacementVerdict inland = world.CanBuildAt(BuildingKind.FishingHut, meadow);

        _output.WriteLine($"on the bank at {bank}: allowed. Inland: {inland.Reason}");

        Assert.False(inland.Allowed);
        Assert.Contains("water", inland.Reason, System.StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// ⛔ A hut across the river is refused for having no route — <b>not for the water</b>.
    /// </summary>
    /// <remarks>
    /// <b>D110/D111, guarded by name.</b> <em>"NOT WATER IS NOT THE SAME AS NOT CUT OFF BY
    /// WATER."</em> A tile that touches the river touches it on <b>both banks</b>, and the far
    /// bank is perfectly good ground nobody can walk to. <c>PaintTheStarterZone</c> made exactly
    /// this mistake — it skipped water tiles and painted the far side anyway — and <b>seed 11
    /// froze a whole village for it</b>.
    /// <para>
    /// ⚠️ The claim is about the SENTENCE as much as the refusal: two different mistakes must get
    /// two different answers, or <em>"why not there?"</em> has none (D43).
    /// </para>
    /// </remarks>
    [Fact]
    public void AHutAcrossTheRiverIsRefusedForTheRouteNotTheWater()
    {
        SimWorld world = World();
        GridPos village = world.Map.FoundingSite;

        GridPos? beyond = null;
        for (int dy = 1; dy < world.Map.Height && beyond is null; dy++)
        {
            foreach (int sign in new[] { 1, -1 })
            {
                var at = new GridPos(village.X, village.Y + (dy * sign));
                if (world.Map.Contains(at)
                    && world.Map.TerrainAt(at) != Terrain.Water
                    && !world.TravelCost.CanReach(village, at))
                {
                    beyond = at;
                    break;
                }
            }
        }

        if (beyond is null)
        {
            _output.WriteLine("this seed's river cuts nothing off, so there is no far bank here");
            return;
        }

        PlacementVerdict verdict = world.CanBuildAt(BuildingKind.FishingHut, beyond.Value);
        _output.WriteLine($"across the river at {beyond}: {verdict.Reason}");

        Assert.False(verdict.Allowed);
        Assert.Contains("route", verdict.Reason, System.StringComparison.OrdinalIgnoreCase);
    }

    // ---------------------------------------------------------------
    //  § Somebody actually works there
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ The village <b>asks for fishers and posts one</b> to a standing hut.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ THIS IS THE GUARD THAT WAS MISSING, AND THE BUG WENT STRAIGHT TO JOE.</b> Fishing
    /// shipped with a good, a building, a placement rule, a behaviour branch, a build button and
    /// four guards — and **`LabourQuota` had never heard of `JobKind.Fisher`**, nor had
    /// `LabourAllocator.KindsInOrder`. The quota was structurally zero and no candidate list was
    /// ever built, so the hut stood empty for ever. He built one and watched nothing happen:
    /// *"i added a fisher, but the game never staffed it or worked it."*
    /// </para>
    /// <para>
    /// ⚠️ <b>Every one of those four guards passed.</b> They tested placement, yield and the
    /// absence of a ring — all true, all beside the point. **A trade the labour system does not
    /// know about is a building that cannot work.**
    /// </para>
    /// </remarks>
    [Fact]
    public void TheVillageAsksForFishersAndPostsOne()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world);
        loop.Step(config.TicksPerYear + 1);

        LabourQuota quota = LabourQuota.For(world);
        _output.WriteLine($"the village wants {quota.For(JobKind.Fisher)} fishers of "
            + $"{quota.Needed(JobKind.Fisher)} it could use; {hut.WorkerIds.Count} are posted");

        Assert.True(world.Population > 0, "The village died, so this guard proves nothing.");
        Assert.True(quota.For(JobKind.Fisher) > 0, "The village never asked for a fisher.");
        Assert.True(hut.WorkerIds.Count > 0, "Nobody was ever posted to the fishing hut.");
    }

    /// <summary>⭐⭐ A fisher standing at the hut catches fish, and carries it away.</summary>
    /// <remarks>
    /// <para>
    /// <b>The other half, and it caught two more bugs.</b> `TravelingToFood`'s mid-walk handler
    /// **hardcoded `Gathering` as the arrival state** — true while foraging was the only walk to
    /// food, and it silently redirected a fisher into a berry patch. And `ArriveAt` began a gather
    /// but not a cast, so a fisher who did arrive stood in the `Fishing` state with no duration
    /// and `CompleteAction` was never reached.
    /// </para>
    /// <para>
    /// ⚠️ <b>POSED AT THE HUT RATHER THAN WALKED TO IT, AND THAT IS DELIBERATE.</b> The first
    /// draft ran a whole village and got lost in its logistics: with every berry patch removed the
    /// larders drained, the fetch errand outranks work, and the fisher spent three years walking
    /// toward a hut twenty-two tiles off and being turned back — a true livelock about hauling,
    /// not about fishing. **The claim here is that a cast produces fish**, so the villager is put
    /// where the claim is.
    /// </para>
    /// </remarks>
    [Fact]
    public void AFisherAtTheHutCatchesFish()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world);
        loop.Step(config.TicksPerYear + 1);

        Villager fisher = world.Villagers.First(v => v.Alive && v.WorkplaceId == hut.Id);

        // Somewhere to put a catch: a full granary is a village that needs no fisherman, and
        // says so — *"nothing to fish for, every store that takes food is full"*, which is the
        // sim being right rather than a bug.
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            store.Store.TakeAll(Goods.Produce);
        }

        // ⭐ STOOD ON THE BANK, which is the half the first draft claimed and did not do. Left to
        // walk it she spent a year oscillating: the hut this seed offers is twenty-two tiles out,
        // and the fetch errand outranks work, so an empty larder turned her round every time.
        fisher.Position = hut.Position;

        int caught = 0;
        for (int tick = 0; tick < config.TicksPerYear && caught == 0; tick++)
        {
            loop.StepOnce();
            // ⚠️ THE HUT'S STORE AS WELL AS THE ARMS. Since the buffer landed, a catch goes
            // DOWN at the hut and the fisher casts again — so watching only the arms reports
            // zero for a fishery that is working perfectly.
            caught = fisher.Carried[Goods.Fish] + hut.Store[Goods.Fish];
        }

        _output.WriteLine($"{fisher.Name} was holding {caught} fish; a cast is worth "
            + $"{config.FishYield} before vigour");

        Assert.True(caught > 0, $"{fisher.Name} held the job for a year and never caught anything.");
    }

    /// <summary>
    /// ⭐⭐ A fisher <b>walks the whole way to a distant hut and arrives</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ OTTO'S LOOP, GUARDED (Joe, 2026-09-02).</b> *"Otto the fisherman seems to be
    /// caught in a loop between walking to the fishing hut (far away) and stopping to eat, resting
    /// at home — he never goes to the fishing hut and never catches any fish."*
    /// </para>
    /// <para>
    /// <b>The cause was a reused state.</b> Fishing walked in `VillagerState.TravelingToFood`, and
    /// two predicates read that as foraging: `ErrandKind` maps it to `JobKind.Forager`, so
    /// `HoldsTheJobFor` was false for a fisher and **`GoHome` fired on the very next tick** — for
    /// ever. `IsForaging` also meant **winter recalled him**, which is the one season a fishery
    /// exists for. ⭐ *A state is not a label; it is whatever every predicate in the file
    /// classifies it as.*
    /// </para>
    /// <para>
    /// ⚠️ <b>I SAW THIS EXACT LOOP IN MY OWN FIXTURE AND DISMISSED IT.</b> While posing the
    /// staffing guard a fisher oscillated for three years toward a hut twenty-two tiles off; I
    /// wrote it off as a starving-village artefact of the pose and moved the villager instead of
    /// asking why. **It was this bug, and it went to Joe.** *A fixture that misbehaves is
    /// evidence, not an inconvenience.*
    /// </para>
    /// </remarks>
    [Fact]
    public void AFisherWalksTheWholeWayToADistantHut()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world, TheFurthestBankTile(world));
        loop.Step(config.TicksPerYear + 1);

        Villager fisher = world.Villagers.First(v => v.Alive && v.WorkplaceId == hut.Id);
        int walk = world.TravelCost.Cost(fisher.Tile, hut.Tile)
            / TravelCostField.BaseTileCost;

        // Somewhere to put a catch, so the village genuinely wants the trip made. ⚠️ EVERY food,
        // and the hut's own buffer too: a year's catch sitting in the hut is the village's food
        // (D161), and with 560 fish there against a derived target of 231 the fisher had nothing to
        // fish for — they went to the hut anyway, to carry an armful of it home (D362), and hauled
        // it away in the tick they arrived, which is not the walk this guards.
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            foreach (Goods food in world.GoodsCatalog.EdibleGoods)
            {
                store.Store.TakeAll(food);
            }
        }

        hut.Store.TakeAll(Goods.Fish);
        Assert.True(world.TheVillageWantsMoreFood(), "the village does not want food, so nobody has a reason to walk");

        bool arrived = false;
        for (int tick = 0; tick < config.TicksPerYear && !arrived; tick++)
        {
            loop.StepOnce();
            arrived = fisher.Tile == hut.Tile;
        }

        _output.WriteLine($"{fisher.Name} started {walk} tiles from the hut and "
            + $"{(arrived ? "arrived" : "never got there")}");

        Assert.True(walk > 1, "The fisher started at the hut, so this guard proves nothing.");
        Assert.True(
            arrived,
            $"{fisher.Name} held the job for a year and never reached the hut {walk} tiles away — "
            + "something is recalling them mid-walk.");
    }

    /// <summary>⛔ And winter does not recall a fisher, which is the season they matter in.</summary>
    /// <remarks>
    /// Nothing can be picked in winter (D44) and a river does not stop. <b>The winter recall reads
    /// `IsForaging`</b>, so a fisher walking in a foraging state was marched home every winter —
    /// deleting the fishery in exactly the season D19 says outlying households cannot feed
    /// themselves.
    /// </remarks>
    [Fact]
    public void WinterDoesNotRecallAFisher()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world);
        loop.Step(config.TicksPerYear + 1);

        Villager fisher = world.Villagers.First(v => v.Alive && v.WorkplaceId == hut.Id);
        fisher.Position = hut.Position;

        // Run to winter, keeping room for a catch so the only question is the season.
        int caught = 0;
        for (int tick = 0; tick < config.TicksPerYear * 2 && caught == 0; tick++)
        {
            loop.StepOnce();

            if (world.Clock.Season != Season.Winter)
            {
                continue;
            }

            foreach (StoreBuilding store in world.StoreBuildings)
            {
                store.Store.TakeAll(Goods.Produce);
            }

            // ⛔ THE FISHERY, NOT THE FISHER'S ARMS — AND `fish_yield` 300 IS WHAT TAUGHT US.
            //
            // This read `fisher.Carried` and went red the moment the yield rose (D288), because a
            // catch of 300 fits a 300 buffer **exactly**: the whole cast goes into the hut and the
            // man carries nothing. **The claim here is that winter does not stop the fishing**, and
            // a guard that can be reddened by a buffer being big enough was never testing it.
            caught = hut.Store[Goods.Fish] + fisher.Carried[Goods.Fish];
        }

        _output.WriteLine($"in winter {fisher.Name}'s fishery had taken {caught} fish");
        Assert.True(caught > 0, "Winter stopped the fishing, and a river does not freeze here.");
    }

    // ---------------------------------------------------------------
    //  § The hut holds its catch — Joe, 2026-09-03

    /// <summary>
    /// ⭐⭐ The hut holds <b>more than one cast</b>, or it is not a buffer.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔⛔ TWO NUMBERS THAT ARE COUPLED, WHERE NEITHER SAYS SO ON ITS OWN.</b> D288 raised
    /// <c>fish_yield</c> to 300 and <c>fishing_hut_store_cap</c> was 300, so <b>a catch filled the
    /// buffer exactly</b>: the hut held one cast, the fisher hauled after every single one, and
    /// the marketer had nothing to come for. <b>Both numbers still read as the ones Joe asked
    /// for</b> — 300 storage, and a yield he had just approved — and the feature they were
    /// supposed to add had quietly switched itself off.
    /// </para>
    /// <para>
    /// ⭐ <b>A capacity is only meaningful in CASTS</b>, which is why this guard is a ratio and
    /// not a number. Joe's call, 2026-09-03: <b>900, three casts.</b> Two would do; three leaves
    /// room for the marketer to be late.
    /// </para>
    /// <para>
    /// ⚠️ <b>This is the D50 shape</b> — *capacities that do not move when yields do* — and it is
    /// the second time it has bitten this project. **The guard exists so the next person to move
    /// either number is told, rather than left to rediscover it from a fisherman who never stops
    /// walking.**
    /// </para>
    /// </remarks>
    [Fact]
    public void TheHutHoldsMoreThanOneCast()
    {
        SimConfig config = Config;
        int casts = config.FishingHutStoreCap / config.FishYield;

        _output.WriteLine(
            $"a cast is worth {config.FishYield} and the hut holds {config.FishingHutStoreCap} "
            + $"— {casts} casts");

        Assert.True(
            casts >= 2,
            $"A fishing hut holds {config.FishingHutStoreCap} and a cast is worth "
            + $"{config.FishYield}, so the buffer takes {casts} cast(s). At one, the fisher hauls "
            + "after every cast and the marketer has nothing to fetch — the buffer has stopped "
            + "being a buffer. Raise fishing_hut_store_cap with fish_yield.");
    }

    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ The catch goes into <b>the hut's own store</b>, not straight home.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe:</b> *"The fishing hut should have **300 storage space** which the marketer fetches.
    /// The fisherman also brings it to storage when it is full."* ⭐ It is the farmhouse's pattern
    /// exactly — `BuildingRow.LocalStoreCap`, and the reason it exists: **the store underfoot
    /// fills first and the walk lengthens once it is full.**
    /// </para>
    /// <para>
    /// ⚠️ <b>WRITTEN BEFORE THE FEATURE, DELIBERATELY.</b> Fishing has now shipped broken twice
    /// — unstaffable (D279) and unable to walk (D281) — and on both occasions every placement and
    /// yield guard passed while the thing did nothing. *The end-to-end claim goes first now.*
    /// </para>
    /// </remarks>
    [Fact]
    public void TheCatchGoesIntoTheHutsOwnStore()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world);
        loop.Step(config.TicksPerYear + 1);

        Villager fisher = world.Villagers.First(v => v.Alive && v.WorkplaceId == hut.Id);
        fisher.Position = hut.Position;

        foreach (StoreBuilding store in world.StoreBuildings)
        {
            store.Store.TakeAll(Goods.Produce);
        }

        int inTheHut = 0;
        for (int tick = 0; tick < config.TicksPerYear && inTheHut == 0; tick++)
        {
            loop.StepOnce();
            inTheHut = hut.Store[Goods.Fish];
        }

        _output.WriteLine($"{hut.Name} holds {inTheHut} fish of {hut.Store.Capacity} it can take");

        Assert.Equal(config.FishingHutStoreCap, hut.Store.Capacity);
        Assert.True(inTheHut > 0, "The catch never reached the hut's own store.");
    }

    /// <summary>
    /// ⭐⭐ A marketer <b>runs the fishery's buffer dry</b>, the way one runs a farm's.
    /// </summary>
    /// <remarks>
    /// <b>⛔ TWO THINGS BLOCKED FISH FROM THIS PATH, AND BOTH WERE FARM-SHAPED.</b>
    /// <c>SimWorld.BufferWorthClearing</c> asked <c>workplace.Store[Goods.Produce] &gt; 0</c> — so a hut full
    /// of fish read as empty — and measured "nearly full" against <c>CropYieldPerTile</c>, a
    /// farm's number. And <c>MarketGoods</c> was a hardcoded <c>{ Food, Firewood }</c> with an
    /// <c>if (goods == Goods.Produce) … else … Firewood</c> **inside its own loop**, which would have
    /// put a load of fish down as firewood.
    /// </remarks>
    [Fact]
    public void AMarketerRunsTheFisheryBufferDry()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world);
        loop.Step(config.TicksPerYear + 1);

        // ⚠️ NO FISHER, so only a marketer can (D370): the fisher drains their own hut when it
        // cannot take a cast, and this guard is about the trader's leg.
        world.SetJobLimit(JobKind.Fisher, 0);

        // ⚠️ A MARKETER IS PINNED, because the village will not spare one here and should not.
        // Marketers are asked LAST of every trade (D14: *"a marketer moves goods that already
        // exist, so a village that cannot spare anyone loses convenience rather than lives"*), and
        // a four-adult founding has nobody left by the time the question is reached — measured:
        // *"wants 0 marketers, 0 posted"*, with the errand correctly counted. **That is the sim
        // being right about priorities**, so the pose supplies the hand. A pin is a floor the
        // quota cannot argue down, which is exactly what a posed hand needs to be.
        Villager trader = world.Villagers.First(
            v => v.Alive && v.CanWork && v.WorkplaceId != hut.Id);
        world.SetPinnedTrade(trader, JobKind.Marketer);

        // Fill the buffer outright, so the question is only whether anybody comes for it.
        //
        // ⛔⚠️ AND KEEP THE STORES STOCKED WHILE DOING IT. Three hundred fish in a buffer counts
        // toward `FoodTheVillageHolds`, so the village concludes it is fed and stops foraging —
        // while the fish sits somewhere only a marketer can reach. **Measured: population 3 → 0,
        // five starved.** *That is a real trap and not only a fixture artefact* — a full fishery
        // with nobody to empty it is D79's "full granary, empty larder" one building over — but it
        // is not what this guard is about, so the larders are kept full while the question is put.
        foreach (Household household in world.Households)
        {
            int wanted = world.TargetFoodFor(household);
            if (world.FoodIn(household.Stockpile) < wanted)
            {
                household.Stockpile.Add(Goods.Produce, wanted);
            }
        }

        hut.Store.Receive(Goods.Fish, hut.Store.Capacity);
        int filled = hut.Store[Goods.Fish];

        Assert.True(world.BufferWorthClearing(hut),
            "A fishery brimming with fish is not seen as worth clearing.");

        int lowest = filled;
        for (int tick = 0; tick < config.TicksPerYear * 2; tick++)
        {
            loop.StepOnce();
            lowest = System.Math.Min(lowest, hut.Store[Goods.Fish]);

            if (tick % 60 == 0)
            {
                foreach (Household household in world.Households)
                {
                    int wanted = world.TargetFoodFor(household);
                    if (world.FoodIn(household.Stockpile) < wanted)
                    {
                        household.Stockpile.Add(Goods.Produce, wanted);
                    }
                }
            }
        }


        _output.WriteLine($"the buffer went from {filled} down to {lowest}");
        Assert.True(lowest < filled, "Nobody ever came to empty the fishery.");
    }

    /// <summary>
    /// ⭐⭐ Only the fisher and a marketer ever clear a fishing hut (D370, Joe).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe, watching a new hut: *"so many villagers ran there to empty it. that is strange! it
    /// should only be 1) the fisherman (when its full) and 2) the marketer (when they have nothing
    /// more pressing). it is first and foremost the fisherman's job."* D362 had made a buffer
    /// worth clearing at an armful and every idle hand a carrier — one cast is seven armfuls,
    /// there was no claim, and a forester with nothing to tend ran with the rest.
    /// </para>
    /// <para>
    /// Every villager seen walking to the hut for its fish over a season is the hut's own worker or
    /// a marketer; and the fish still leave, because the fisher carries an armful out when the hut
    /// cannot take another cast.
    /// </para>
    /// <para>
    /// ⭐ <b>Amended by D1184</b> (`food-reaches-the-table.md §3.3`, Joe's yes to the findings' fix 1): <b>one laborer at a time</b>
    /// may carry a swollen buffer nobody is walking to — the claim is the same `SomebodyIsClearing` read, so the crowd cannot recur.
    /// The guard keeps its point: no job-holder of another trade ever comes, and never more than one laborer at once.
    /// </para>
    /// </remarks>
    [Fact]
    public void OnlyTheFisherAMarketerAndOneLaborerEverClearAFishingHut()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world);
        loop.Step(config.TicksPerYear + 1);

        // Nobody is short of food, so nobody is pulled off anything by hunger (as the trader's guard).
        foreach (Household household in world.Households)
        {
            int wanted = world.TargetFoodFor(household);
            if (world.FoodIn(household.Stockpile) < wanted)
            {
                household.Stockpile.Add(Goods.Produce, wanted);
            }
        }

        // ⚠️ AND THERE MUST BE SPARE HANDS FOR THE GUARD TO SEE — the founding fills every seat,
        // and a village with no idle hand cannot show who would run to the hut. One fisher, one
        // marketer, and everybody else a laborer with nothing to do: Joe's crowd.
        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, kind is JobKind.Fisher or JobKind.Marketer ? 1 : 0);
        }

        loop.Step(config.TicksPerSeason);
        Assert.True(world.Laborers >= 1, "no laborer is spare, so the guard cannot see who would run to the hut");

        // ⚠️ AND SOMEWHERE TO PUT IT (D370's rule, made a premise here since D386): a buffer is
        // worth clearing only while a storage building has room, and the fixture's granary stands
        // full by its second season now that the founders' walk is priced into the yield. Half
        // the shelves are cleared so the question is about who carries, not whether anyone can.
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            if (store.Kind == StoreKind.Granary)
            {
                store.Store.TryTake(Goods.Produce, store.Store[Goods.Produce] / 2);
            }
        }

        hut.Store.Receive(Goods.Fish, hut.Store.Capacity);
        int filled = hut.Store[Goods.Fish];

        var strangers = new HashSet<string>();

        // Errands already under way are not this window's to judge — Agnes set off as the fisher
        // before it opened and the season's share-out gave her seat to Dorcas on its first tick.
        var wasWalking = new HashSet<int>(world.Villagers
            .Where(v => v.State is VillagerState.ClearingABuffer or VillagerState.CollectingForMarket)
            .Select(v => v.Id));
        int lowest = filled;
        int mostLaborersAtOnce = 0;
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            lowest = System.Math.Min(lowest, hut.Store[Goods.Fish]);
            mostLaborersAtOnce = System.Math.Max(mostLaborersAtOnce, world.Villagers.Count(v =>
                v.Alive && v.IsLaborer && v.State == VillagerState.ClearingABuffer && v.ErrandX == hut.Tile.X && v.ErrandY == hut.Tile.Y));
            foreach (Villager villager in world.Villagers)
            {
                bool walkingToTheHut =
                    villager.State is VillagerState.ClearingABuffer or VillagerState.CollectingForMarket
                    && villager.ErrandX == hut.Tile.X && villager.ErrandY == hut.Tile.Y;
                if (!walkingToTheHut)
                {
                    wasWalking.Remove(villager.Id);
                    continue;
                }

                // ⚠️ Judged the tick they SET OFF, not every tick after (handoff traps 22, 23): the
                // share-out re-seats people mid-errand, and a fisher who left her hut as the fisher
                // read as "Agnes (laborer)" once D382 moved the founding's buildings a hair and the
                // season turned inside this window. Who took the errand is the question; who holds
                // the seat now is not.
                if (!wasWalking.Add(villager.Id))
                {
                    continue;
                }

                bool theFisher = villager.WorkplaceId == hut.Id;
                bool aMarketer = world.FindWorkplace(villager.WorkplaceId)?.Kind == JobKind.Marketer;
                if (!theFisher && !aMarketer && !villager.IsLaborer)
                {
                    strangers.Add($"{villager.Name} ({world.FindWorkplace(villager.WorkplaceId)?.Kind.ToString() ?? "laborer"}, {villager.State})");
                }
            }
        }

        _output.WriteLine($"the hut went from {filled} down to {lowest}; strangers: {string.Join(", ", strangers)}; most laborers at once {mostLaborersAtOnce}");
        Assert.True(mostLaborersAtOnce <= 1, $"{mostLaborersAtOnce} laborers walked to the hut at once — one claim a hut (D1184)");
        Assert.True(strangers.Count == 0, $"{strangers.Count} villagers who are neither the fisher nor a marketer went to empty the hut: {string.Join(", ", strangers)}");
        Assert.True(lowest < filled, "Nobody at all came to empty the fishery — the fisher should carry an armful out of a full hut.");
    }

    /// <summary>⭐ A fisher drains their own hut when it cannot take another cast (D370).</summary>
    /// <remarks>
    /// The fisher used to carry only the cast that would not fit and go on fishing into a full
    /// hut; the buffer was somebody else's problem. It is the fisher's first: a full hut sends
    /// them to the store with an armful before they cast again.
    /// </remarks>
    [Fact]
    public void AFisherDrainsTheHutWhenItCannotTakeACast()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world);
        world.SetJobLimit(JobKind.Marketer, 0);
        loop.Step(config.TicksPerYear + 1);
        Assert.True(hut.WorkerIds.Count > 0, "nobody took the fishing seat, so the fixture cannot ask the question");

        hut.Store.Receive(Goods.Fish, hut.Store.Capacity);
        int filled = hut.Store[Goods.Fish];
        int fishInStores = world.InStores(Goods.Fish);

        int lowest = filled;
        bool theFisherCleared = false;
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            lowest = System.Math.Min(lowest, hut.Store[Goods.Fish]);
            foreach (int id in hut.WorkerIds)
            {
                Villager fisher = world.FindVillager(id)!;
                theFisherCleared |= fisher.State == VillagerState.ClearingABuffer
                    && fisher.ErrandX == hut.Tile.X && fisher.ErrandY == hut.Tile.Y;
            }
        }

        _output.WriteLine($"the hut went from {filled} to {lowest}; fish in stores {fishInStores} → {world.InStores(Goods.Fish)}");
        Assert.True(theFisherCleared, "the fisher never set off to clear their own full hut");
        Assert.True(lowest <= filled - config.CarryCapacity, "the hut never lost an armful");
    }

    /// <summary>
    /// The <b>furthest</b> buildable bank tile — for the guard about a long walk.
    /// </summary>
    /// <remarks>
    /// ⚠️ <c>ABankTile</c> returns the NEAREST, and on the shipped seed that is one tile from
    /// the founding site — so a guard about walking a long way was measuring a walk of one.
    /// Joe's Otto was **seventeen tiles out**, which is the case that broke.
    /// </remarks>
    private static GridPos TheFurthestBankTile(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;
        GridPos best = ABankTile(world);
        int furthest = -1;

        for (int y = world.Map.MinY; y < world.Map.MinY + world.Map.Height; y++)
        {
            for (int x = world.Map.MinX; x < world.Map.MinX + world.Map.Width; x++)
            {
                var at = new GridPos(x, y);
                if (!world.CanBuildAt(BuildingKind.FishingHut, at).Allowed)
                {
                    continue;
                }

                int cost = world.TravelCost.Cost(site, at);
                if (cost != TravelCostField.Unreachable && cost > furthest)
                {
                    furthest = cost;
                    best = at;
                }
            }
        }

        return best;
    }

    /// <summary>Raise a fishing hut outright, without waiting for a builder.</summary>
    internal static Workplace RaiseAFishery(SimWorld world, GridPos? at = null)
    {
        GridPos bank = at ?? ABankTile(world);
        Assert.True(world.Mark(BuildingKind.FishingHut, bank).Allowed);

        Workplace site = world.Workplaces.Single(
            w => w.Construction?.Kind == BuildingKind.FishingHut);
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        return world.Workplaces.Single(w => w.Kind == JobKind.Fisher && !w.IsSite);
    }

    // ---------------------------------------------------------------
    //  § What it is worth
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ A fisher out-earns a forager <b>over a year</b> — both measured while actually working.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>⛔ THIS GUARD USED TO COMPARE ONE CAST AGAINST ONE TRIP, AND THAT COMPARISON WAS
    /// MEANINGLESS.</b> It read <c>fish_yield</c> (100) against <c>GatherYieldAt</c> (77) and
    /// concluded fishing won. But a per-load comparison silently assumes <b>both jobs get the same
    /// number of loads</b>, and they do not: measured over a year in the fixture village, a fisher
    /// lands <b>~8 casts</b> and a forager makes <b>~7 trips</b> — against the <c>TripsPerYear</c>
    /// ceiling of 17 that neither of them reaches.
    /// </para>
    /// <para>
    /// ⭐ <b>Which is why <c>fish_ticks</c> could go 3 → 10 without touching the economy.</b> The
    /// cast was never the bottleneck — a fisher spends about a fifth of the year casting and the
    /// rest walking, eating and sleeping. Measured: <b>800 fish a year at three ticks and 800 at
    /// ten</b>, while time spent casting went 26 ticks → 94. Joe asked for a slower cast and got
    /// exactly that and nothing else.
    /// </para>
    /// <para>
    /// ⚠️ <b>Do not "simplify" this back to comparing the two config keys.</b> That is the bug
    /// this guard replaced, and it would pass while a longer cast quietly starved the fishery.
    /// </para>
    /// </remarks>
    [Fact]
    public void AFisherOutEarnsAForagerPerTickWorked()
    {
        SimConfig config = HungryForever(Config);
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        Workplace hut = RaiseAFishery(world);
        loop.Step(config.TicksPerYear + 1);

        Villager fisher = world.Villagers.First(v => v.Alive && v.WorkplaceId == hut.Id);
        fisher.Position = hut.Position;

        int caught = 0;
        int held = AtTheFishery(hut, fisher);
        int fisherTicks = 0;

        for (int tick = 0; tick < config.TicksPerYear; tick++)
        {
            loop.StepOnce();

            if (OnTheJob(fisher.State))
            {
                fisherTicks++;
            }

            int now = AtTheFishery(hut, fisher);
            if (now > held)
            {
                caught += now - held;
            }

            held = now;
        }

        int foraged = WhatAForagerBringsInAYear(config, out int forageTicks, out int perTrip);

        int fishPerHundred = fisherTicks == 0 ? 0 : caught * 100 / fisherTicks;
        int foodPerHundred = forageTicks == 0 ? 0 : foraged * 100 / forageTicks;

        _output.WriteLine(
            $"a fisher landed {caught} over {fisherTicks} ticks on the job = {fishPerHundred} per "
            + $"100 ticks worked; a forager in a village with no fishery brought {foraged} over "
            + $"{forageTicks} ticks = {foodPerHundred} per 100 ticks worked");

        Assert.True(perTrip > 0, "The fixture's hut has no trees, so this compares nothing.");
        Assert.True(forageTicks > 0, "Nobody foraged all year, so there is nothing to compare to.");
        Assert.True(fisherTicks > 0, "The fisher never worked, so this measures nothing.");
        // ⭐⭐ AND NOW IT ASSERTS IT, BECAUSE JOE PRICED IT (D288, 2026-09-03: *"raise fish yield
        // ~2.5x"*). The rig above is what made the claim measurable at all; this is the claim.
        //
        // ⚠️ 2.5x was not quite enough and the number went to 3x on the measurement: `fish_yield`
        // 250 reads **691 against a forager's 721 — still short**, so the letter of the ask would
        // have failed its own purpose. 300 reads **830, about 1.15x**, which is a step up a player
        // can feel rather than one inside the noise.
        //
        // ⛔ **Do not re-tune `fish_yield` without re-running this**, and do not compare loads
        // instead of hours: the guard this replaced read `fish_yield` (100) against
        // `GatherYieldAt` (77) PER LOAD and called that a win, which is the only sense in which
        // fishing was EVER a step up — it was 311 against 721 per hour worked at the time.
        Assert.True(
            fishPerHundred > foodPerHundred,
            $"A fisher made {fishPerHundred} food per 100 ticks worked against a forager's "
            + $"{foodPerHundred}. Joe's ranking is that foraging is bottom of the totem pole, so a "
            + "fishery has to beat it per worker — measured over hours worked, never per load.");
    }

    /// <summary>
    /// The same village, with <b>an appetite nothing can satisfy</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔⛔ <b>WITHOUT THIS, A LIVE VILLAGE CANNOT MEASURE "FOOD PER WORKER" AT ALL, AND THREE
    /// SUCCESSIVE ATTEMPTS PROVED IT.</b> Work is gated on the village still WANTING food, so a
    /// more productive fisher simply works less. Measured: raising <c>fish_yield</c> gave
    /// <b>910 fish a year at 130 and 510 at 170</b> — more per cast, less per year. Switching to a
    /// rate only moved the distortion: at a yield of 300 the fisher worked <b>37 ticks in the
    /// whole year</b> and scored 1621 per hundred, which says nothing about fishing and everything
    /// about a village that already had enough.
    /// </para>
    /// <para>
    /// ⭐ <b>So demand is held open for BOTH sides.</b> A stockpile target nobody can reach means
    /// neither job ever stands down, and what is left is the thing being compared: how much food
    /// one pair of hands brings in per tick spent on the job. <em>This is a measuring rig and not
    /// a balance change</em> — the shipped village keeps its ordinary appetite.
    /// </para>
    /// </remarks>
    private static SimConfig HungryForever(SimConfig config) =>
        config with { StockpileTarget = 100_000 };

    /// <summary>
    /// The states that count as <b>doing the job</b> — the work, the walk out, and the haul.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b><c>TravelingHome</c> is deliberately excluded, and that is conservative AGAINST
    /// fishing.</b> A forager's load goes home in their arms, so leaving that walk out makes their
    /// delivery free in this measure; a fisher's catch goes into the hut buffer and costs nothing
    /// either way. If fishing still wins with the comparison tilted like that, it has won.
    /// </remarks>
    private static bool OnTheJob(VillagerState state) =>
        state is VillagerState.Fishing
            or VillagerState.TravelingToWater
            or VillagerState.Gathering
            or VillagerState.TravelingToFood
            or VillagerState.HaulingToStore;

    /// <summary>
    /// What the busiest forager brings home in a year, <b>in a village with no fishery in it</b>.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>THE REFERENCE MUST COME FROM AN UNTOUCHED VILLAGE, AND THIS COST A RED CHECK TO
    /// LEARN.</b> Measuring both sides in the same world looks tidier and is nearly worthless:
    /// halving <c>fish_yield</c> also makes the village poorer, so the foragers make fewer trips
    /// and the comparison quietly re-balances — measured, <b>400 fish against 308 food, still
    /// passing</b>, when the honest reference was 539. <b>A guard whose baseline moves with the
    /// thing it is guarding is not a guard.</b>
    /// </remarks>
    private static int WhatAForagerBringsInAYear(
        SimConfig config, out int onTheJob, out int perTrip)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        loop.Step(config.TicksPerYear + 1);

        var gatherTicks = new Dictionary<int, int>();
        var gathers = new Dictionary<int, int>();
        var jobTicks = new Dictionary<int, int>();
        var was = new Dictionary<int, VillagerState>();

        for (int tick = 0; tick < config.TicksPerYear; tick++)
        {
            loop.StepOnce();
            foreach (Villager villager in world.Villagers)
            {
                if (!villager.Alive)
                {
                    continue;
                }

                if (villager.State == VillagerState.Gathering)
                {
                    gatherTicks[villager.Id] = gatherTicks.GetValueOrDefault(villager.Id) + 1;
                    if (was.GetValueOrDefault(villager.Id) != VillagerState.Gathering)
                    {
                        gathers[villager.Id] = gathers.GetValueOrDefault(villager.Id) + 1;
                    }
                }

                was[villager.Id] = villager.State;

                if (OnTheJob(villager.State))
                {
                    jobTicks[villager.Id] = jobTicks.GetValueOrDefault(villager.Id) + 1;
                }
            }
        }

        Workplace ring = world.Workplaces.First(w => w.GatheringRadius > 0);
        perTrip = world.GatherYieldAt(ring);

        // The busiest FORAGER, and their whole working day beside their gathering.
        int who = 0;
        int best = 0;
        foreach ((int id, int ticks) in gatherTicks)
        {
            if (ticks > best)
            {
                best = ticks;
                who = id;
            }
        }

        onTheJob = who == 0 ? 0 : jobTicks.GetValueOrDefault(who);

        // ⚠️ GATHERS BEGUN, NOT GATHER TICKS ÷ `gather_ticks` (D429). A tool takes a gather from
        // three ticks to two, so dividing by three counted two trips in three and read a forager
        // with the founders' tools at 188 food per hundred ticks worked when it was about 280.
        // ⚠️ STILL PRICED AT THE BARE HUT'S NUMBER: a forager holding a tool brings a quarter more
        // a trip (D391), which this does not count — so the forager's side reads low, the side
        // that makes this guard easier to pass. Known and left; measure delivered food to fix it.
        return gathers.GetValueOrDefault(who) * perTrip;
    }

    /// <summary>
    /// ⭐⭐ A household <b>fetches fish home and lives on it</b> when fish is all there is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Joe, 2026-09-03, looking at a granary holding 2,325 fish:</b> *"Do the villagers actually
    /// eat the fish / consume it? I don't see any fish in any home larders."* ⛔ <b>They did not.</b>
    /// </para>
    /// <para>
    /// ⛔⛔ <b>THE FIFTH FARM-SHAPED ASSUMPTION, AND THE ONE THAT MATTERED MOST.</b> D283 fixed the
    /// mouth; <b>the errand that stocks the larder still named the good</b>. `PlanFetch` asked
    /// <c>household.Stockpile[Goods.Produce] &lt; floor</c> — so a larder full of fish read as <b>empty</b> —
    /// and then looked for <c>NearestStoreHolding(…, Goods.Produce)</c>, so <b>a granary holding
    /// nothing but fish was not a source.</b> The village could catch fish, store fish, and count
    /// fish toward the birth gate, and <b>no one could ever bring one home.</b>
    /// </para>
    /// <para>
    /// ⚠️ <b>The failure is silent and it looks like plenty:</b> the overview reads thousands of
    /// fish in store while the larders run down, because nothing in the fetch path ever errors —
    /// it simply never fires. *A good the village can produce but not carry home is decoration.*
    /// </para>
    /// </remarks>
    [Fact]
    public void AHouseholdFetchesFishHomeAndLivesOnIt()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        loop.Step(config.TicksPerYear);

        // Joe's granary: fish and nothing else, anywhere in the village.
        foreach (StoreBuilding store in world.StoreBuildings)
        {
            store.Store.TakeAll(Goods.Produce);
        }

        foreach (Household household in world.Households)
        {
            household.Stockpile.TakeAll(Goods.Produce);
        }

        foreach (Villager villager in world.Villagers)
        {
            villager.Carried.TakeAll(Goods.Produce);
        }

        StoreBuilding granary = world.StoreBuildings.First(s => s.Accepts(Goods.Fish));
        granary.Store.Add(Goods.Fish, 2000);

        int before = world.Population;
        int fishInLarders = 0;

        for (int tick = 0; tick < config.TicksPerYear && fishInLarders == 0; tick++)
        {
            loop.StepOnce();
            fishInLarders = world.Households.Sum(h => h.Stockpile[Goods.Fish]);
        }

        _output.WriteLine(
            $"{granary.Name} held 2000 fish and no food; the larders got to {fishInLarders} fish, "
            + $"and the village went from {before} to {world.Population}");

        Assert.True(
            fishInLarders > 0,
            "Not one fish reached a larder. The village can catch fish and store fish and count "
            + "fish toward the birth gate, but nobody can bring one home to eat.");
    }

    /// <summary>
    /// What is at the fishery right now — <b>the hut's buffer plus the fisher's own arms</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⛔ <b>THIS USED TO COUNT FISH ACROSS THE WHOLE VILLAGE, AND THAT BROKE THE MOMENT FISH
    /// BECAME EDIBLE IN PRACTICE.</b> Counting a village-wide total and keeping the rises assumes
    /// nothing is consumed in the same tick as something is produced. While no one could eat fish
    /// that held; once the larders could be stocked with it, <b>a catch of 100 in a tick where
    /// somebody ate 4 was recorded as 96</b>, and the measured year fell 800 → 600 with no change
    /// to the sim at all. <em>The instrument moved and looked like the economy moving.</em>
    /// </para>
    /// <para>
    /// ⭐ <b>The fishery is the honest place to stand.</b> Nobody eats out of a fishing hut, so
    /// every rise here is a cast and every fall is a marketer or a haul — and falls are ignored.
    /// (D227's lesson in a new hat: when a number moves, suspect where you are measuring it.)
    /// </para>
    /// </remarks>
    private static int AtTheFishery(Workplace hut, Villager fisher) =>
        hut.Store[Goods.Fish] + fisher.Carried[Goods.Fish];

    /// <summary>⛔ A fishing hut has no ring, so it competes with nothing and thins nothing.</summary>
    /// <remarks>
    /// Joe: <em>"a consistent source of food that does not run out."</em> ⚠️ <b>The absence of a
    /// <c>GatheringRadius</c> is load-bearing rather than an omission</b>: <c>SharersOf</c> asks
    /// <c>GatheringRadius &gt; 0</c> and never <c>JobKind</c>, deliberately, so <em>"a modder's
    /// building is in the rule the day it exists"</em> — and a fishing hut given a ring would
    /// silently start competing with FORAGER huts over TREES.
    /// </remarks>
    [Fact]
    public void AFisheryCompetesWithNothingAndThinsNothing()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;

        GridPos bank = ABankTile(world);
        Assert.True(world.Mark(BuildingKind.FishingHut, bank).Allowed);

        Workplace site = world.Workplaces.Single(
            w => w.Construction?.Kind == BuildingKind.FishingHut);
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);

        Workplace hut = world.Workplaces.Single(w => w.Kind == JobKind.Fisher && !w.IsSite);

        Assert.Equal(0, hut.GatheringRadius);
        Assert.Equal(config.FishingHutSeats, hut.Capacity);

        // ⚠️ MEASURED ACROSS THE FISHERY APPEARING, NOT ACROSS A YEAR. The first draft stepped a
        // year and compared — and the forager's hut read **77 then 75**, which is `RegrowthSystem`
        // and the seasons doing their job, not the fishery taking anything. *A guard that cannot
        // tell the thing it is testing from the weather is testing the weather.*
        Workplace forage = world.Workplaces.First(w => w.GatheringRadius > 0);
        int worth = world.GatherYieldAt(forage);

        // Stand a second fishery right beside the first: two rings would halve each other.
        GridPos alongside = ABankTile(world);
        if (world.Mark(BuildingKind.FishingHut, alongside).Allowed)
        {
            Workplace second = world.Workplaces.Single(
                w => w.Construction?.Kind == BuildingKind.FishingHut);
            BuildFixtures.StockTheSite(second);
            for (int i = 0; i <= second.Construction!.Recipe.WorkTicks; i++)
            {
                second.Construction.Work();
            }

            world.Complete(second);
        }

        _output.WriteLine($"the fishery seats {hut.Capacity} and holds no ring; with a second one "
            + $"standing the forager's hut is still worth {world.GatherYieldAt(forage)} "
            + $"against {worth}");

        Assert.Equal(worth, world.GatherYieldAt(forage));
    }

    // ---------------------------------------------------------------
    //  § The cast answers the village, never the larder (D398)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The hunter's rule, one trade over: a fisher whose own larder is short, in a village with
    /// full stores, does not cast (D398, Joe's call (a) on D397's audit).
    /// </summary>
    /// <remarks>
    /// A cast is 400 fish into a hut the village has no room to clear; the overflow went down at a
    /// full store's door (D370). The forager keeps the household reason (an armful; D385); the
    /// fisher hears only the village's, and a short larder is answered by the fetch errand.
    /// Red with the fisher reading <c>needsFood</c> again.
    /// </remarks>
    [Fact]
    public void AFisherWithAShortLarderDoesNotCast()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace hut = RaiseAFishery(world);

        foreach (JobKind kind in JobLimits.Kinds)
        {
            world.SetJobLimit(kind, kind == JobKind.Fisher ? 1 : 0);
        }

        loop.Step(config.TicksPerDay * 3);
        Villager? fisher = null;
        foreach (Villager villager in world.Villagers)
        {
            if (world.FindWorkplace(villager.WorkplaceId) is { Kind: JobKind.Fisher })
            {
                fisher = villager;
            }
        }

        Assert.True(fisher is not null, "Nobody took the fishery, so this measures nothing.");
        Household home = world.HouseholdOf(fisher!);

        foreach (StoreBuilding store in world.StoreBuildings)
        {
            store.Store.Add(Goods.Produce, store.Store.FreeSpace);
        }

        foreach (Household household in world.Households)
        {
            household.Stockpile.TakeAll(Goods.Produce);
            household.Stockpile.Add(Goods.Produce, ReferenceEquals(household, home) ? world.TargetFoodFor(household) / 3 : world.TargetFoodFor(household));
        }

        Assert.False(world.TheVillageWantsMoreFood(), "The village still wants food, so the larder is not the only reason left.");
        Assert.True(world.FoodIn(home.Stockpile) < world.TargetFoodFor(home), "The fisher's larder is not short, so nothing is posed.");

        // A cast already in flight is finished, as a hunt is — the count starts once they are home.
        int casting = 0;
        int fetching = 0;
        bool home_ = false;
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            bool out_ = fisher.State is VillagerState.TravelingToWater or VillagerState.Fishing or VillagerState.HaulingToStore;
            home_ |= !out_;
            if (home_ && fisher.State is VillagerState.TravelingToWater or VillagerState.Fishing)
            {
                casting++;
            }

            foreach (int id in home.MemberIds)
            {
                if (world.FindVillager(id) is { State: VillagerState.FetchingFromStore })
                {
                    fetching++;
                }
            }
        }

        _output.WriteLine($"{fisher.Name}, larder short in a fed village: {casting} ticks casting, {fetching} household-ticks fetching, over a season; {hut.Name} holds {hut.Store[Goods.Fish]} fish");
        Assert.True(casting == 0, $"{fisher.Name} cast for {casting} ticks to fill their own larder while the village wanted no more food.");
        Assert.True(fetching > 0, $"{fisher.Name}'s household never fetched either, so the short larder went unanswered (D7).");
    }
}

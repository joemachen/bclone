using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// The forester's hut, and the first thing in this game that puts something back —
/// <c>specs/forests-and-gathering.md</c>, slice 4.
/// </summary>
/// <remarks>
/// <para>
/// <b>Joe:</b> <em>"Foresters can plant trees/forests in a painted area — this will allow the
/// user to sculpt their forests to their own desires."</em>
/// </para>
/// <para>
/// <b>⭐ Every other job consumes or converts.</b> A forester with planting on is the only
/// worker who leaves the valley richer than they found it — which is what makes over-clearing
/// recoverable rather than terminal (§0.1: *you lose villagers, not runs*), and therefore what
/// has to exist before the thickets can retire.
/// </para>
/// <para>
/// <b>Lands beside the tree stands, retiring nothing</b> — so no golden moves until somebody
/// places one. The same licence the gatherer's hut took beside the thickets.
/// </para>
/// </remarks>
public sealed class ForesterHutTests
{
    private readonly ITestOutputHelper _output;

    public ForesterHutTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static SimLoop Loop(SimConfig config) =>
        SimFactory.CreatePhase0(config, new InMemoryLogSink());

    /// <summary>Raise a forester's hut outright, without waiting years for a builder.</summary>
    private static Workplace RaiseAHut(SimWorld world, GridPos at)
    {
        Assert.True(world.Mark(BuildingKind.ForesterHut, at).Allowed, $"Could not mark at {at}.");

        Workplace site = Assert.Single(
            world.Workplaces, place => place.Construction?.Kind == BuildingKind.ForesterHut);

        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        GridPos where = site.Tile;
        world.Complete(site);

        return Assert.Single(
            world.Workplaces,
            place => place.Kind == JobKind.Forester && place.Tile == where && !place.IsSite);
    }

    /// <summary>A buildable, bare tile near the village.</summary>
    /// <summary>
    /// Staff the hut under test, and make sure somebody actually works it.
    /// </summary>
    /// <remarks>
    /// ⚠️ <b>A PIN AND THE FOUNDING'S OWN HUT SHUT (D473).</b> <c>SetStaffing</c> is a ceiling,
    /// not a summons. On the fixture's per-stage valley the village is four hands — two on food,
    /// a woodcutter, and the founding's forester hut takes the one forester the quota wants — so
    /// the hut under test was never worked ("nobody ever worked the hut") and every claim about
    /// what a worked hut does was vacuous. The guards are about the hut, not the allocator, so the
    /// village is told plainly: the founding hut takes nobody, and one adult is kept on forestry.
    /// </remarks>
    private static void KeepAForesterAt(SimWorld world, Workplace hut)
    {
        foreach (Workplace other in world.Workplaces)
        {
            if (other.Kind == JobKind.Forester && other.Id != hut.Id && !other.IsSite)
            {
                world.SetStaffing(other, 0);
            }
        }

        world.SetStaffing(hut, hut.Capacity);
        world.SetPinnedTrade(world.Villagers.First(v => v.Alive && v.CanWork), JobKind.Forester);
    }

    private static GridPos ClearGroundNear(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 1; radius < 12; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (!world.HasSomethingToHarvest(at)
                        && world.CanBuildAt(BuildingKind.ForesterHut, at).Allowed)
                    {
                        return at;
                    }
                }
            }
        }

        throw new Xunit.Sdk.XunitException("Nowhere buildable near the founding site.");
    }

    /// <summary>Give the hut every tile of one kind within reach. Returns how many.</summary>
    private static int GiveGround(SimWorld world, Workplace hut, int reach, bool wooded)
    {
        int given = 0;
        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (!world.Map.Contains(at))
                {
                    continue;
                }

                bool isWood = world.Map.TerrainAt(at) == Terrain.Forest;
                if (isWood != wooded || (!wooded && world.Map.TerrainAt(at) != Terrain.Grass))
                {
                    continue;
                }

                if (world.PaintWorkGround(hut, at).Allowed)
                {
                    given++;
                }
            }
        }

        return given;
    }

    // ---------------------------------------------------------------
    //  The building
    // ---------------------------------------------------------------

    /// <summary>It is a forester's workplace — the job kind is reused for the third time.</summary>
    [Fact]
    public void ItIsAForestersWorkplace()
    {
        SimWorld world = Loop(Config).World;
        Workplace hut = RaiseAHut(world, ClearGroundNear(world));

        Assert.Equal(JobKind.Forester, hut.Kind);
        Assert.Equal(VillageEconomy.RequiredForesterSeats(Config), hut.Capacity);
        // D146: a new hut FELLS AND PLANTS — the toggle is felling, and planting is simply
        // what owning painted ground means. Joe: "planting should be on by default for a
        // painted area and felling should be the toggle on/off."
        Assert.Equal(WorkMode.FellAndPlant, hut.Mode);
        Assert.Equal(Workplace.DefaultMode, hut.Mode);
    }

    /// <summary>Putting a tree back costs more than taking one down — and it is derived.</summary>
    /// <remarks>
    /// <b>The number that decides whether over-clearing is a mistake or a shrug.</b> Stated as
    /// a multiple of felling rather than as its own tick count, so the two cannot drift apart.
    /// </remarks>
    [Fact]
    public void PlantingCostsMoreThanFelling()
    {
        SimConfig config = Config;

        Assert.True(VillageEconomy.PlantTicks(config) > config.CutTicks,
            "Planting that costs no more than felling makes a cleared valley meaningless.");

        // And the consequence is derived and sane: re-wooding the ground one pair of hands
        // keeps should be a job of years, not of days or of never.
        int years = VillageEconomy.YearsToRewoodOnesGround(config);
        _output.WriteLine($"plant {VillageEconomy.PlantTicks(config)} ticks against "
            + $"{config.CutTicks} to fell; one forester re-woods their ground in ~{years} years");

        Assert.True(years >= 1, "Re-wooding a whole ground inside a year is not a mistake at all.");
        Assert.True(years <= 40, $"Re-wooding takes {years} years, which is never rather than slow.");
    }

    // ---------------------------------------------------------------
    //  ⭐ Felling its own ground, and putting it back
    // ---------------------------------------------------------------

    /// <summary>⭐ A forester fells the ground the player gave it, and the wood recedes.</summary>
    /// <remarks>
    /// A tree stand yields forever from a spot you stand on — the placeholder this replaces.
    /// A hut's timber has a location and a quantity, so felling it takes it off the map where
    /// the player can see the gap.
    /// </remarks>
    [Fact]
    public void ItFellsItsOwnGroundAndTheWoodRecedes()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        int given = GiveGround(world, hut, 5, wooded: true);
        Assert.True(given > 0, "The hut was given no woodland, so nothing was tested.");

        int woodedBefore = CountOwnedForest(world, hut);
        KeepAForesterAt(world, hut);

        // ⚠️ THE LOW-WATER MARK, NOT THE COUNT AT THE END, AND D126 IS WHY. This read the
        // owned woodland after three years and asked whether it had shrunk — which was the
        // right question in a valley where nothing grew back. It is the wrong one now: the
        // ground is re-wooded in about a year, so three years of hard felling can finish on
        // the same count it started with. **The test began failing because the valley got
        // better, not because the forester stopped working.**
        //
        // What the claim actually is — *felling takes the wood off the map where the player
        // can see the gap* — is a statement about the gap existing, not about it being
        // permanent. So sample it: the wood must be visibly thinner at some point than the
        // day the hut was staffed.
        // Measured when this was written: 13 tiles given, 13 wooded at the start and 13 at
        // the end — and **48 logs in the warehouse**. The felling was never in doubt.
        int thinnest = woodedBefore;
        for (int step = 0; step < config.TicksPerYear * 3; step += 10)
        {
            loop.Step(10);
            int now = CountOwnedForest(world, hut);
            if (now < thinnest)
            {
                thinnest = now;
            }
        }

        _output.WriteLine($"{given} tiles given; wooded {woodedBefore} → thinnest {thinnest} → "
            + $"{CountOwnedForest(world, hut)} after three years, "
            + $"{world.LogsInWarehouses()} logs in store");

        Assert.True(thinnest < woodedBefore,
            "Three years of foresters and not one tree came down on their own ground.");
    }

    /// <summary>⭐ And with planting on, the ground comes back.</summary>
    /// <remarks>
    /// <b>The only worker in this game who leaves the valley richer than they found it.</b>
    /// This is the guard that has to pass before the thickets can retire, because after that a
    /// felled ring is a village with no food.
    /// </remarks>
    [Fact]
    public void WithPlantingOnTheGroundComesBack()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        int given = GiveGround(world, hut, 5, wooded: false);
        Assert.True(given > 0, "The hut was given no bare ground, so nothing was tested.");

        int woodedBefore = CountOwnedForest(world, hut);
        KeepAForesterAt(world, hut);

        loop.Step(config.TicksPerYear * 5);

        int woodedAfter = CountOwnedForest(world, hut);
        _output.WriteLine($"{given} bare tiles given; wooded {woodedBefore} → {woodedAfter} "
            + "after five years of planting");

        Assert.True(woodedAfter > woodedBefore,
            "Five years of planting and the ground is as bare as it started.");
    }

    /// <summary>Planting carries nothing home — it is a trade, not a free good.</summary>
    /// <remarks>
    /// A forester who plants all year feeds nobody and stocks no timber. **That is the trade
    /// the player makes when they switch the mode**, and it is why planting is a mode rather
    /// than a second job that could run alongside.
    /// </remarks>
    [Fact]
    public void PlantingBringsNothingBack()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        GiveGround(world, hut, 5, wooded: false);
        KeepAForesterAt(world, hut);

        // ⚠️ HALF A YEAR, NOT A YEAR, AND D137 IS WHY. The claim is that *the planting errand*
        // yields nothing, and it still holds — but a tending forester now fells whatever is
        // standing on their ground, and D126 grows a sapling into a tree inside a year. Run for
        // a full year and the hut correctly plants its bare ground, waits for it, and starts
        // felling it, so "planting brings nothing back" stops being a statement about planting
        // and becomes a statement about how fast the valley grows.
        int logsBefore = world.TotalLogs();
        loop.Step(config.TicksPerYear / 2);

        _output.WriteLine($"half a year of planting: logs {logsBefore} → {world.TotalLogs()}");

        // Other people are still felling elsewhere, so this asserts the planters themselves
        // never turn up carrying anything.
        foreach (Villager villager in world.Villagers)
        {
            if (villager.Alive && villager.WorkplaceId == hut.Id)
            {
                Assert.Equal(0, villager.CarriedLogs);
            }
        }
    }

    // ---------------------------------------------------------------
    //  ⭐ The toggle means its label, and only its label (D142)
    // ---------------------------------------------------------------

    /// <summary>⭐ With planting on, a fell is still priced as a fell.</summary>
    /// <remarks>
    /// <para>
    /// <b>D137 made planting a second errand and the default, and the duration went on
    /// asking the mode</b> — <c>Mode == Plant ? PlantTicks : CutTicks</c>, which was right
    /// while the two were exclusive. From the moment tending became the default, <b>every
    /// fell in the village billed three times its own price</b>, and nothing on screen said
    /// so: the forester still walked to a tree and still came home with logs, just slowly.
    /// </para>
    /// <para>
    /// It cost <c>TheVillageSurvivesWithTheMarketSwitchedOff</c> — the village fell to zero
    /// — which is D36's promise that switching the market off costs convenience and never
    /// lives. A guard on the duration is cheaper than a 300-year one.
    /// </para>
    /// </remarks>
    [Fact]
    public void AFellIsPricedAsAFellEvenWithPlantingOn()
    {
        // ⚠️ POSED WITHOUT TOOLS (D429): an axe now takes a third off a fell (4 → 3), so with the
        // founders' tools in hand the longest fell read 3. The claim is which price a fell is
        // billed at — a fell's or a planting's — not what a tool does to it (`ToolsTests`).
        SimConfig config = Config with { CartTools = 0 };
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        Assert.Equal(WorkMode.FellAndPlant, hut.Mode);
        Assert.True(GiveGround(world, hut, 5, wooded: true) > 0, "The hut was given no woodland.");
        KeepAForesterAt(world, hut);

        // Anti-vacuity (D7): if the two prices were the same this guard could not fail.
        Assert.True(VillageEconomy.PlantTicks(config) > config.CutTicks);

        int fells = 0;
        int longest = 0;

        for (int tick = 0; tick < config.TicksPerYear; tick++)
        {
            loop.StepOnce();

            foreach (Villager villager in world.Villagers)
            {
                if (!villager.Alive
                    || villager.WorkplaceId != hut.Id
                    || villager.State != VillagerState.Cutting)
                {
                    continue;
                }

                // Only the fells. A tending forester genuinely does plant once its ground
                // is bare, and that errand is allowed to cost what planting costs.
                var at = new GridPos(villager.ErrandX, villager.ErrandY);
                if (world.Map.TerrainAt(at) != Terrain.Forest)
                {
                    continue;
                }

                fells++;
                longest = System.Math.Max(longest, villager.ActionTicksRemaining);
            }
        }

        _output.WriteLine($"{fells} felling ticks watched; longest {longest} against "
            + $"cut {config.CutTicks} and plant {VillageEconomy.PlantTicks(config)}");

        Assert.True(fells > 0, "Nobody felled anything in a year, so nothing was tested.");
        Assert.Equal(config.CutTicks, longest);
    }

    /// <summary>⭐ Felling switched off means it never fells — the toggle means its label.</summary>
    /// <remarks>
    /// <para>
    /// <b>This is D142's guard turned round, and the reason it had to turn is D146.</b> It was
    /// <c>PlantingOffMeansItNeverPlants</c>, and there is no longer a state where a hut refuses
    /// to plant: <em>painting ground for a hut is the instruction to keep it wooded</em>, so
    /// planting is unconditional and <b>felling</b> is what the player toggles. The claim the
    /// guard exists to make — <em>the toggle does what its label says</em> — is unchanged; only
    /// which way round it points.
    /// </para>
    /// <para>
    /// Measured over a year rather than posed, because the failure D142 found was a
    /// <em>race</em> — the tile changing between choosing it and arriving — and a race wants a
    /// run rather than a single arranged tick.
    /// </para>
    /// </remarks>
    [Fact]
    public void FellingOffMeansItNeverFells()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        hut.Mode = WorkMode.PlantOnly;
        Assert.False(world.MayFell(hut));

        // ⚠️ WOODED **AND** BARE GROUND, AND THE FIRST VERSION OF THIS GUARD WAS VACUOUS
        // WITHOUT IT. Given only woodland, a hut that may not fell has nothing to do — so
        // `ForesterSeatsWithGroundToPlant` is zero, the village does not staff it, and "no tree
        // came down" is true because nobody was there. Correct behaviour, useless test. With
        // bare tiles to plant, the hut is genuinely worked all year and the standing trees have
        // to survive somebody being sent past them.
        int wooded = GiveGround(world, hut, 5, wooded: true);
        int bare = GiveGround(world, hut, 5, wooded: false);
        Assert.True(wooded > 0, "The hut was given no woodland, so nothing was tested.");
        Assert.True(bare > 0, "The hut was given no bare ground, so nobody will work it.");
        KeepAForesterAt(world, hut);

        int woodedAtTheStart = CountOwnedForest(world, hut);
        int lowest = woodedAtTheStart;
        int felled = 0;
        int everStaffed = 0;

        for (int tick = 0; tick < config.TicksPerYear; tick++)
        {
            loop.StepOnce();
            lowest = System.Math.Min(lowest, CountOwnedForest(world, hut));
            everStaffed = System.Math.Max(everStaffed, hut.WorkerIds.Count);

            foreach (Villager villager in world.Villagers)
            {
                if (villager.Alive
                    && villager.WorkplaceId == hut.Id
                    && villager.State == VillagerState.Cutting
                    && world.Map.TerrainAt(new GridPos(villager.ErrandX, villager.ErrandY))
                        == Terrain.Forest)
                {
                    felled++;
                }
            }
        }

        _output.WriteLine(
            $"felling off: {wooded} wooded and {bare} bare tiles given, {woodedAtTheStart} "
            + $"wooded at the start, lowest {lowest} over a year; {felled} felling ticks on a "
            + $"standing tree; most hands ever at the hut {everStaffed}.");

        // Anti-vacuity: somebody has to have been posted there, or nothing was tested.
        Assert.True(everStaffed > 0, "Nobody ever worked the hut, so no tree was ever at risk.");

        Assert.Equal(0, felled);
        Assert.True(lowest >= woodedAtTheStart,
            $"The hut's woodland fell from {woodedAtTheStart} to {lowest} with felling switched off.");
    }

    /// <summary>⭐ A capped hut replants; it does not go and do something else (Joe, D146).</summary>
    /// <remarks>
    /// <b>Joe's ordering, and it overturns what I argued in D145.</b> <i>"A capped hut can
    /// replant. Priority should be replant → extra-hands labour. It just shouldn't fell if it
    /// has met its cap."</i> D145 stopped the forester outright on the reasoning that freeing
    /// hands is half of what a limit is for — which is true of the woodcutter, whose only errand
    /// makes the good being capped, and wrong here: putting trees back adds no logs, and a wood
    /// left half-felled because the warehouse filled is the state §0.1 spends its whole argument on.
    /// </remarks>
    [Fact]
    public void ACappedHutPlantsRatherThanStopping()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        int given = GiveGround(world, hut, 5, wooded: false);
        Assert.True(given > 0, "The hut was given no bare ground, so nothing was tested.");

        // Felling is ON, and the cap is what stops it — this is the state D145 got wrong.
        Assert.Equal(WorkMode.FellAndPlant, hut.Mode);
        world.SetStockLimit(Goods.Logs, 0);
        Assert.False(world.MayFell(hut), "A met log limit must stop the felling.");

        int woodedBefore = CountOwnedForest(world, hut);
        KeepAForesterAt(world, hut);

        int everStaffed = 0;
        for (int tick = 0; tick < config.TicksPerYear * 5; tick++)
        {
            loop.StepOnce();
            everStaffed = System.Math.Max(everStaffed, hut.WorkerIds.Count);
        }

        int woodedAfter = CountOwnedForest(world, hut);
        _output.WriteLine(
            $"capped at 0 logs: {given} bare tiles given, wooded {woodedBefore} → {woodedAfter} "
            + $"after five years; most hands ever at the hut {everStaffed} of {hut.Capacity}; "
            + $"quota wants {Kith.Sim.World.LabourQuota.For(world).Foresters} foresters");

        Assert.True(woodedAfter > woodedBefore,
            "A hut held by the log limit stood idle for five years instead of putting its "
            + "ground back.");
    }

    /// <summary>
    /// Rock and saplings are not ground to plant, so a hut owning only those asks for no seats.
    /// </summary>
    /// <remarks>
    /// <b>Found in D434, fixed in the small-fixes pass (D448).</b> The planting demand counted
    /// every owned tile that was not woodland, while <see cref="SimWorld.NextGroundToWork"/> only
    /// ever plants on grass — so a hut whose paint covered a seam, or whose ground was already
    /// planted and growing, kept asking for seats nobody could use. Posed on the derived number
    /// alone (trap 143): a staffing guard would be pinned by the player's number. The last half
    /// holds the two readers to one answer: a single grass tile is both a seat and the errand.
    /// </remarks>
    [Fact]
    public void RockAndSaplingsAreNotGroundToPlant()
    {
        SimWorld world = Loop(Config).World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        int given = GiveGround(world, hut, 2, wooded: false);
        Assert.True(given > 1, "The hut was given too little bare ground to pose rock and saplings.");
        world.SetStockLimit(Goods.Logs, 0);

        IReadOnlyList<int> owned = world.Zones.WorkGroundOf(hut.Id);
        for (int i = 0; i < owned.Count; i++)
        {
            Assert.True(world.SetTerrain(
                world.Zones.PositionOf(owned[i]), i % 2 == 0 ? Terrain.Rock : Terrain.Sapling));
        }

        Assert.Equal(0, world.ForesterSeatsWithGroundToPlant());
        Assert.Null(world.NextGroundToWork(hut, hut.Tile));

        // ⚠️ Not under a building (D1126): owned[0] was a founding building's tile, planted under until then.
        GridPos bare = owned.Select(world.Zones.PositionOf).First(t => !world.SomethingStandsAt(t));
        Assert.True(world.SetTerrain(bare, Terrain.Grass));

        Assert.Equal(hut.Places, world.ForesterSeatsWithGroundToPlant());
        Assert.Equal(bare, world.NextGroundToWork(hut, hut.Tile));
    }

    // ---------------------------------------------------------------
    //  It changes nothing until somebody uses it
    // ---------------------------------------------------------------

    /// <summary>A village where nobody has touched a mode hashes as it always did.</summary>
    /// <remarks>
    /// The same licence the queue rank and the stock limits take, and the reason step B moves
    /// no golden: a control that is a provable no-op until used can ship without re-taking a
    /// single fifty-year hash.
    /// </remarks>
    [Fact]
    public void ModesAreSilentUntilSomebodySwitchesOne()
    {
        SimWorld untouched = Loop(Config).World;
        SimWorld switched = Loop(Config).World;

        Assert.Equal(StateHash.Compute(untouched), StateHash.Compute(switched));

        // ⚠️ SWITCHED TO THE NON-DEFAULT, WHICHEVER THAT CURRENTLY IS (D137, D146). This set `Plant`,
        // which was the switch until Joe made tending the default — after which "switching
        // one" meant setting it to what it already was, and the hash correctly did not move.
        // The guard is about the sentinel tracking the default, so it has to switch AWAY from
        // whatever the default currently is.
        Workplace stand = switched.Workplaces.First(place => place.Kind == JobKind.Forester);
        Assert.Equal(Workplace.DefaultMode, stand.Mode);
        stand.Mode = WorkMode.PlantOnly;

        Assert.NotEqual(StateHash.Compute(untouched), StateHash.Compute(switched));
    }

    // ---------------------------------------------------------------
    //  ⭐ Planting waits for spring (D728, `forests-and-gathering.md §10`)
    // ---------------------------------------------------------------

    /// <summary>Planting is every season but winter — the calendar's rule, beside sowing and reaping.</summary>
    /// <remarks>
    /// Joe, 2026-11-11: <i>"should a forester plant trees in the winter? seems weird. am i wrong?"</i> He was not:
    /// the ground is frozen, and this game's winters are white.
    /// </remarks>
    [Fact]
    public void PlantingIsEverySeasonButWinter()
    {
        Assert.True(SeasonRules.IsPlanting(Season.Spring));
        Assert.True(SeasonRules.IsPlanting(Season.Summer));
        Assert.True(SeasonRules.IsPlanting(Season.Fall));
        Assert.False(SeasonRules.IsPlanting(Season.Winter));
    }

    /// <summary>
    /// ⭐ A forester with only bare ground plants in autumn, plants nothing all winter and says why, and plants again
    /// in spring.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Counted by the young bit (D220), not by grass turning to sapling.</b> The regrowth sweep seeds grass that
    /// touches wood in every season, and a seeded sapling carries no young bit — so the sweep cannot pass for a
    /// forester planting, and a forester planting cannot hide behind the sweep.
    /// </para>
    /// <para>
    /// Stepped one tick at a time across the whole winter, so a planting stint that set out in autumn and finished in
    /// winter would be seen: <c>SimWorld.Plant</c> is the door every sapling goes in by, and it is the guarantee.
    /// </para>
    /// </remarks>
    [Fact]
    public void AForesterPlantsNothingInWinterAndPlantsAgainInSpring()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        // ⚠️ More ground than a year of planting covers (D728's first run: 53 tiles, all planted by winter's end under
        // the old rule, so spring planted 0 there and a spring guard on that ground would have proved nothing).
        int given = GiveGround(world, hut, 8, wooded: false);
        Assert.True(given > 80, $"The hut was given {given} bare tiles — too few to outlast a year of planting.");
        KeepAForesterAt(world, hut);

        // ⚠️ Felling off — a wood that is resting. Under the default the first spring's saplings are trees by the next
        // spring and are felled before anything is planted (D146's order), so spring planted 0 under both rules.
        hut.Mode = WorkMode.PlantOnly;

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);

        // ⚠️ A winter's firewood in every hearth. The founding forester's hut is shut (the pin) and this wood is resting,
        // so nobody fells, the woodcutters have no logs, and the fixture village froze to the last soul before spring —
        // and a spring guard on a dead village proved nothing (D728's second run: alive 0 at the end of spring).
        foreach (Household household in world.Households)
        {
            household.Stockpile.Receive(Goods.Firewood, System.Math.Min(500, household.Stockpile.FreeSpace));
        }

        int inAutumn = PlantedOverTheSeason(loop, hut, out _, out _);

        int inWinter = PlantedOverTheSeason(loop, hut, out string? note, out string? card);
        Assert.Equal(Season.Spring, world.Clock.Season);
        int inSpring = PlantedOverTheSeason(loop, hut, out _, out _);

        _output.WriteLine($"{given} bare tiles; planted autumn {inAutumn}, winter {inWinter}, spring {inSpring}; "
            + $"in winter the forester said \"{note}\" and the hut said \"{card}\"");

        Assert.True(inAutumn > 0, "Nothing was planted in autumn either, so winter's zero would prove nothing.");
        Assert.Equal(0, inWinter);
        Assert.True(inSpring > 0, "Nothing was planted in spring — the rule stopped planting for good, not for winter.");
        Assert.Contains("frozen", note ?? string.Empty);
        Assert.Contains("frozen", card ?? string.Empty);
    }

    /// <summary>Felling goes on all winter — the rule touches planting and nothing else.</summary>
    [Fact]
    public void AForesterFellsInWinter()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        int given = GiveGround(world, hut, 5, wooded: true);
        Assert.True(given > 0, "The hut was given no wooded ground, so nothing was tested.");
        KeepAForesterAt(world, hut);

        // ⚠️ Trees FELLED, tick by tick — not the wood's net count, which this test read until D1365: the hut's ground lies on the
        // founders' home paint, and once the work brush cleared that paint (Joe: "Yes, clear it") its felled tiles could regrow,
        // three felled and three grown back over one winter, so the net said nothing came down when three trees did.
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        List<GridPos> owned = world.Zones.WorkGroundOf(hut.Id).Select(world.Zones.PositionOf).ToList();
        Dictionary<GridPos, Terrain> was = owned.ToDictionary(t => t, t => world.Map.TerrainAt(t));
        int felled = 0;
        while (world.Clock.Season != Season.Spring)
        {
            loop.StepOnce();
            foreach (GridPos t in owned)
            {
                Terrain now = world.Map.TerrainAt(t);
                felled += was[t] == Terrain.Forest && now != Terrain.Forest ? 1 : 0;
                was[t] = now;
            }
        }

        _output.WriteLine($"{given} wooded tiles given; {felled} felled over the winter");
        Assert.True(felled > 0, "Not one tree came down all winter — the rule stopped the felling too.");
    }

    /// <summary>The planting demand is zero in winter, as the farm's is out of season.</summary>
    [Fact]
    public void NoPlantingSeatsAreWantedInWinter()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        foreach (Workplace other in world.Workplaces.Where(w => w.Kind == JobKind.Forester && !w.IsSite))
        {
            world.SetStaffing(other, 0);
        }

        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        Assert.True(GiveGround(world, hut, 3, wooded: false) > 0, "No bare ground given.");

        FarmFixtures.StepToTheStartOf(loop, Season.Fall);

        // ⚠️ Fresh ground at autumn (D1126): its first ground is planted out by now, and until D1126 the seat was held open only
        // by the grass under its own roof, which nobody reached — and which is no ground to plant now.
        Assert.True(GiveGround(world, hut, 5, wooded: false) > 0, "No bare ground left to give at autumn.");
        int inAutumn = world.ForesterSeatsWithGroundToPlant();
        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        int inWinter = world.ForesterSeatsWithGroundToPlant();

        Assert.Equal(hut.Places, inAutumn);
        Assert.Equal(0, inWinter);
    }

    /// <summary>The door itself: <c>Plant</c> refuses grass in winter and takes it in spring.</summary>
    [Fact]
    public void PlantRefusesInWinter()
    {
        SimConfig config = Config;
        SimLoop loop = Loop(config);
        SimWorld world = loop.World;

        GridPos grass = ClearGroundNear(world);
        Assert.Equal(Terrain.Grass, world.Map.TerrainAt(grass));

        FarmFixtures.StepToTheStartOf(loop, Season.Winter);
        Assert.False(world.Plant(grass));
        Assert.Equal(Terrain.Grass, world.Map.TerrainAt(grass));

        FarmFixtures.StepToTheStartOf(loop, Season.Spring);
        Assert.True(world.Plant(grass));
        Assert.Equal(Terrain.Sapling, world.Map.TerrainAt(grass));
    }

    /// <summary>
    /// ⛔ A forester never plants on the fountain's square (D1116) — found on his Ashbourne: the fountain was raised on a forester's
    /// ground, and saplings went in on its paving and in its basin. The square is on the hut's ground, with one free tile beyond it:
    /// the free tile is planted, no tile of the square is, and the hut has no ground left to plant.
    /// </summary>
    /// <remarks>
    /// ⭐ Since D1126 no building is planted under (<see cref="AForesterNeverPlantsUnderABuilding"/>); this guard keeps the square's
    /// ring, which is open ground to a walker, in that rule.
    /// </remarks>
    [Fact]
    public void AForesterNeverPlantsOnTheFountainsSquare()
    {
        SimLoop loop = Loop(Config);
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world, ClearGroundNear(world));
        world.FountainLearned = true;
        GridPos? at = null;
        for (int r = 3; r <= 8 && at is null; r++)
        {
            for (int dy = -r; dy <= r && at is null; dy++)
            {
                for (int dx = -r; dx <= r && at is null; dx++)
                {
                    var tile = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) == r && world.CanBuildAt(BuildingKind.Fountain, tile).Allowed
                        && world.FootprintOf(BuildingKind.Fountain, tile).CoveredTiles().All(t => world.Map.TerrainAt(t) == Terrain.Grass
                            && world.CanPaintWorkGround(hut, t).Allowed))
                    {
                        at = tile;
                    }
                }
            }
        }

        Assert.True(at is not null, "No bare ground by the hut for the fountain's square.");
        List<GridPos> square = world.FootprintOf(BuildingKind.Fountain, at!.Value).CoveredTiles();
        foreach (GridPos t in square)
        {
            Assert.True(world.PaintWorkGround(hut, t).Allowed);
        }

        Assert.True(world.Mark(BuildingKind.Fountain, at.Value).Allowed);
        Workplace site = world.Workplaces.Last(w => w.IsSite && w.Construction!.Kind == BuildingKind.Fountain);
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        Assert.NotNull(world.TheFountain);
        GridPos? free = null;
        for (int r = 1; r <= 3 && free is null; r++)
        {
            foreach (GridPos t in new[] { new GridPos(hut.Tile.X - r, hut.Tile.Y), new GridPos(hut.Tile.X, hut.Tile.Y - r), new GridPos(hut.Tile.X + r, hut.Tile.Y), new GridPos(hut.Tile.X, hut.Tile.Y + r) })
            {
                if (free is null && world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Grass && !world.SomethingStandsAt(t)
                    && world.PaintWorkGround(hut, t).Allowed)
                {
                    free = t;
                }
            }
        }

        Assert.True(free is not null, "No free bare tile for the hut.");
        Assert.All(square, t => Assert.False(world.Plant(t), $"A sapling went in on the fountain's square at {t}."));
        KeepAForesterAt(world, hut);

        for (int tick = 0; tick < Config.TicksPerSeason && world.Map.TerrainAt(free!.Value) == Terrain.Grass; tick++)
        {
            loop.StepOnce();
        }

        _output.WriteLine($"fountain at {at}, free ground at {free}: {world.Map.TerrainAt(free!.Value)} by {world.Clock}");
        Assert.All(square, t => Assert.Equal(Terrain.Grass, world.Map.TerrainAt(t)));
        Assert.Equal(Terrain.Sapling, world.Map.TerrainAt(free.Value));

        // The square's grass is no ground to plant: with the free tile planted, the hut has none, and wants no planter.
        Assert.False(world.HasGroundToPlant(hut), "The fountain's square was counted as ground to plant.");
        Assert.Null(world.NextGroundToWork(hut, hut.Tile));
    }

    /// <summary>
    /// ⛔ No forester plants under any building (D1126, Joe: <i>"yes stop saplings from growing under buildings"</i>,
    /// `gifts.md §14`). A forester's ground can be painted where a building stands — the hut's own tiles, a home's — and he
    /// planted there unseen, the saplings growing into trees under the roof. Given only such ground, the hut has nothing to
    /// plant; given one open tile beside it, that tile is planted and no covered one is.
    /// </summary>
    [Fact]
    public void AForesterNeverPlantsUnderABuilding()
    {
        SimLoop loop = Loop(Config);
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world, ClearGroundNear(world));

        var under = new List<GridPos>();
        GridPos? free = null;
        for (int dy = -6; dy <= 6; dy++)
        {
            for (int dx = -6; dx <= 6; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (!world.Map.Contains(at) || world.Map.TerrainAt(at) != Terrain.Grass || !world.CanPaintWorkGround(hut, at).Allowed)
                {
                    continue;
                }

                if (world.StandsOn(at))
                {
                    under.Add(at);
                }
                else if (free is null && !world.SomethingStandsAt(at) && Math.Abs(dx) + Math.Abs(dy) >= 2)
                {
                    free = at;
                }
            }
        }

        Assert.True(under.Count >= 2, $"Only {under.Count} bare tile(s) under a building by the hut: the test is blind.");
        Assert.True(free is not null, "No open bare tile by the hut.");
        foreach (GridPos t in under)
        {
            Assert.True(world.PaintWorkGround(hut, t).Allowed);
        }

        Assert.All(under, t => Assert.False(world.Plant(t), $"A sapling went in under a building at {t}."));
        Assert.All(under, t => Assert.Equal(Terrain.Grass, world.Map.TerrainAt(t)));
        Assert.False(world.HasGroundToPlant(hut), "Ground under a building was counted as ground to plant.");
        Assert.Null(world.NextGroundToWork(hut, hut.Tile));

        Assert.True(world.PaintWorkGround(hut, free!.Value).Allowed);
        Assert.True(world.HasGroundToPlant(hut));
        Assert.Equal(free.Value, world.NextGroundToWork(hut, hut.Tile));
        KeepAForesterAt(world, hut);
        for (int tick = 0; tick < Config.TicksPerSeason && world.Map.TerrainAt(free.Value) == Terrain.Grass; tick++)
        {
            loop.StepOnce();
        }

        _output.WriteLine($"{under.Count} tiles under a building, free ground at {free}: {world.Map.TerrainAt(free.Value)} by {world.Clock}");
        Assert.Equal(Terrain.Sapling, world.Map.TerrainAt(free.Value));
        Assert.All(under, t => Assert.Equal(Terrain.Grass, world.Map.TerrainAt(t)));
        Assert.False(world.HasGroundToPlant(hut), "With the open tile planted, the ground under a building was left to plant.");
    }

    /// <summary>A bridge's ends are not planted either (D1126): <c>SomethingStandsAt</c> is the one question, as regrowth asks it.</summary>
    [Fact]
    public void AForesterNeverPlantsOnABridgesEnd()
    {
        SimWorld world = Loop(Config with { BridgeUnlockPopulation = 0 }).World;
        Bridge bridge = BridgeTests.RaiseABridge(world, BridgeTests.ACrossing(world));

        // Its ends stand in the wood here, so they are laid bare first: grass under a bridge's end is what a forester would plant.
        List<GridPos> ends = bridge.Tiles().Where(t => world.BridgeLandsOn(t) && world.Map.TerrainAt(t) != Terrain.Water).ToList();
        Assert.True(ends.Count > 0, "No land under the bridge's ends: the test is blind.");
        Assert.All(ends, t => Assert.True(world.SetTerrain(t, Terrain.Grass)));
        Assert.All(ends, t => Assert.False(world.Plant(t), $"A sapling went in on the bridge's end at {t}."));
    }

    /// <summary>
    /// Step to the start of the next season, one tick at a time, counting the hut's grass that became a <i>young</i>
    /// sapling — a forester's, never the sweep's (D220) — and the last thing its forester and its card said.
    /// </summary>
    private static int PlantedOverTheSeason(SimLoop loop, Workplace hut, out string? note, out string? card)
    {
        SimWorld world = loop.World;
        Season season = world.Clock.Season;
        IReadOnlyList<int> owned = world.Zones.WorkGroundOf(hut.Id);
        var was = new Terrain[owned.Count];
        for (int i = 0; i < owned.Count; i++)
        {
            was[i] = world.Map.TerrainAt(world.Zones.PositionOf(owned[i]));
        }

        int planted = 0;
        note = null;
        card = null;
        // A step runs its systems on the clock it starts on and moves the tick after (`SimLoop.StepOnce`), so every
        // step taken while the clock reads this season is this season's — the last one, that turns it, included.
        while (world.Clock.Season == season)
        {
            loop.StepOnce();

            for (int i = 0; i < owned.Count; i++)
            {
                GridPos at = world.Zones.PositionOf(owned[i]);
                Terrain now = world.Map.TerrainAt(at);
                if (now == Terrain.Sapling && was[i] == Terrain.Grass && world.Map.IsYoungSapling(at))
                {
                    planted++;
                }

                was[i] = now;
            }

            if (world.Clock.Season != season)
            {
                break;
            }

            foreach (Villager villager in world.Villagers)
            {
                if (villager.Alive && villager.WorkplaceId == hut.Id && villager.WorkNote.Length > 0)
                {
                    note = villager.WorkNote;
                }
            }

            card = world.IdleNote(hut) ?? card;
        }

        return planted;
    }

    private static int CountOwnedForest(SimWorld world, Workplace hut)
    {
        int wooded = 0;
        foreach (int index in world.Zones.WorkGroundOf(hut.Id))
        {
            if (world.Map.TerrainAt(world.Zones.PositionOf(index)) == Terrain.Forest)
            {
                wooded++;
            }
        }

        return wooded;
    }
}

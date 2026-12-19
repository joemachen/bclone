using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W6 piece 3, the infirmary (`specs/health.md §7`; Joe's calls, D983: <i>"All as recommended"</i>): learned the first time three
/// lie fevered at once; a bigger herbalist's house, 3×2, six beds, kept by the herbalist's own trade; the fevered within three
/// days' walk of home go to a free bed there instead of home, are kept apart (they pass it to nobody's roof) and are tended as they
/// lie down; warm while its herbalist is seated; its words on the card, in the log and on the stone.
/// </summary>
public sealed class InfirmaryTests
{
    /// <summary>The fixture village with the shipped fever on (the fixture keeps it off, D955).</summary>
    private static SimConfig Config => VillageFixtures.Village with { FeverDays = 10 };

    /// <summary>Nobody starts a fever of their own, and nobody catches one: every fever here is given by the test.</summary>
    private static SimConfig Quiet(SimConfig c) => c with
    {
        FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0,
        FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0, HealthFallIllOneInDays = int.MaxValue,
    };

    private static SimLoop Founded(SimConfig? config = null) => SimFactory.CreatePhase0(config ?? Config, new InMemoryLogSink());

    private static void At(SimWorld world, int season) =>
        world.Tick = (ulong)world.Config.TicksPerDay * (ulong)world.Config.DaysPerSeason * (ulong)season;

    private static void ADay(SimWorld world)
    {
        world.Tick += (ulong)world.Config.TicksPerDay;
        new HealthSystem().Execute(world);
    }

    private static Villager[] Living(SimWorld world) => world.Villagers.Where(v => v.Alive).ToArray();

    /// <summary>An infirmary raised outright beside the founding, its seat taken by a pinned herbalist (the hut's pose).</summary>
    internal static (Workplace Infirmary, Villager Herbalist) RaiseAnInfirmary(SimWorld world, int remedies = 0)
    {
        world.FirstIllnessTick ??= 0UL;
        world.FirstOutbreakTick ??= 0UL;
        Workplace infirmary = FoodChainTests.RaiseA(world, BuildingKind.Infirmary);
        world.VillageSharesOutWork = false;
        Villager hand = world.Villagers.First(v => v.Alive && v.CanTakeAJob);
        foreach (Workplace other in world.Workplaces)
        {
            other.WorkerIds.Remove(hand.Id);
        }

        infirmary.WorkerIds.Add(hand.Id);
        hand.WorkplaceId = infirmary.Id;
        hand.PinnedTrade = JobKind.Herbalist;
        infirmary.Store.Receive(Goods.Remedy, remedies);
        return (infirmary, hand);
    }

    private static void StepDays(SimLoop loop, int days)
    {
        for (int t = 0; t < loop.World.Config.TicksPerDay * days; t++)
        {
            loop.StepOnce();
        }
    }

    // ---------------------------------------------------------------
    //  Step 1 — the first outbreak
    // ---------------------------------------------------------------

    /// <summary>⭐ Learned the first time three lie fevered at once (Joe's call 2) — not at two; once, with its moment.</summary>
    [Fact]
    public void TheInfirmaryIsLearnedTheFirstTimeThreeLieFeveredAtOnce()
    {
        SimWorld world = Founded(Quiet(Config)).World;
        At(world, 11); // a third winter, the herbs known since the founding: past the floor (call 13(a))
        world.FirstIllnessTick = 0;
        Villager[] v = Living(world);
        Assert.Equal(world.NoOutbreakYet, world.WhyNotYet(BuildingKind.Infirmary));
        Assert.Contains("once the herbs have been known two years", world.NoOutbreakYet, StringComparison.Ordinal);
        world.GiveAFever(v[0]);
        world.GiveAFever(v[1]);
        ADay(world);
        Assert.Null(world.FirstOutbreakTick);
        world.GiveAFever(v[2]);
        ADay(world);
        Assert.Equal(world.Tick, world.FirstOutbreakTick);
        Assert.Null(world.WhyNotYet(BuildingKind.Infirmary));
        Moment moment = Assert.Single(world.Moments, m => m.Title == "The first outbreak");
        Assert.StartsWith("Three lie fevered in ", moment.Body, StringComparison.Ordinal);
        Assert.EndsWith("an infirmary can be built now; the herbalist's hut will keep it in remedies.", moment.Body, StringComparison.Ordinal);

        ulong first = world.Tick;
        world.GiveAFever(v[3]);
        ADay(world);
        Assert.Equal(first, world.FirstOutbreakTick);
        Assert.Single(world.Moments, m => m.Title == "The first outbreak");
    }

    /// <summary>
    /// ⭐ The floor (Joe's call 13(a), D987): three fevered at once teach it only once the herbs have been known two years — the hut
    /// first. A day short, nothing; two years, learned.
    /// </summary>
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void NotBeforeTheHerbsHaveBeenKnownTwoYears(int yearsKnown, bool learned)
    {
        SimWorld world = Founded(Quiet(Config)).World;
        At(world, 11);
        ulong year = (ulong)world.Config.TicksPerYear;
        world.FirstIllnessTick = world.Tick + (ulong)world.Config.TicksPerDay - (year * (ulong)yearsKnown) - (learned ? (ulong)world.Config.TicksPerDay : 0UL);
        foreach (Villager v in Living(world).Take(3))
        {
            world.GiveAFever(v);
        }

        ADay(world);
        Assert.Equal(learned, world.FirstOutbreakTick is not null);
    }

    /// <summary>The ablation the goldens are proven by: <c>infirmary_outbreak_at</c> 0, or fever off, and it is never learned.</summary>
    [Theory]
    [InlineData(0, 10)]
    [InlineData(3, 0)]
    public void OffItIsNeverLearned(int outbreakAt, int feverDays)
    {
        SimWorld world = Founded(Quiet(Config) with { InfirmaryOutbreakAt = outbreakAt, FeverDays = feverDays }).World;
        At(world, 3);
        foreach (Villager v in Living(world).Take(4))
        {
            v.FeverDay = 1;
            v.FeverYear = world.Clock.Year;
        }

        ADay(world);
        Assert.Null(world.FirstOutbreakTick);
    }

    /// <summary>Joe's numbers ship (D983): three at once, six beds, 3×2, 30 logs and 12 stone, one herbalist — the hut's trade.</summary>
    [Fact]
    public void JoesNumbersShip()
    {
        SimConfig c = ShippedConfig.Load();
        Assert.Equal((3, 6, 30, 12, 1), (c.InfirmaryOutbreakAt, c.InfirmaryBeds, c.InfirmaryLogs, c.InfirmaryStone, c.InfirmaryCapacity));
        Assert.Equal(2, c.InfirmaryAfterHerbsYears);
        SimWorld world = Founded(c).World;
        BuildingRow row = world.BuildingsCatalog[BuildingKind.Infirmary]!;
        Assert.Equal(("infirmary", 3, 2, 1), (row.Name, row.ExtentWidth, row.ExtentHeight, row.Seats));
        Assert.Equal(0, row.GatheringRadius); // the beds, not the herbs (call 11, D987)
        Assert.Equal(JobKind.Herbalist, world.BuildingsCatalog.EmployedBy(BuildingKind.Infirmary));
    }

    [Fact]
    public void ARaisedInfirmaryIsAHerbalistsWorkplace()
    {
        SimWorld world = Founded().World;
        (Workplace infirmary, _) = RaiseAnInfirmary(world);
        Assert.Equal((JobKind.Herbalist, BuildingKind.Infirmary), (infirmary.Kind, infirmary.RaisedAs));
        Assert.True(SimWorld.IsAnInfirmary(infirmary));
        Assert.False(SimWorld.IsAnInfirmary(FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut)));
    }

    [Theory]
    [InlineData(-1, 6, 2)]
    [InlineData(3, 0, 2)]
    [InlineData(3, 6, -1)]
    public void ANegativeOutbreakNoBedsOrANegativeFloorIsRefused(int outbreakAt, int beds, int floor) =>
        Assert.Throws<SimConfigException>(() => (Config with { InfirmaryOutbreakAt = outbreakAt, InfirmaryBeds = beds, InfirmaryAfterHerbsYears = floor }).Validate());

    [Theory]
    [InlineData("outbreak")]
    [InlineData("bed")]
    public void TheInfirmaryFieldsAreHashed(string field)
    {
        SimWorld world = Founded().World;
        ulong before = StateHash.Compute(world);
        switch (field)
        {
            case "outbreak": world.FirstOutbreakTick = 0; break;
            case "bed": Living(world)[0].BedAt = 5; break;
            default: throw new ArgumentOutOfRangeException(nameof(field), field, "no such field");
        }

        Assert.NotEqual(before, StateHash.Compute(world));
    }

    /// <summary>Both survive a save and a load; a save from before reads no outbreak and nobody in a bed.</summary>
    [Fact]
    public void TheInfirmaryFieldsAreSaved()
    {
        SimLoop loop = Founded();
        Villager a = Living(loop.World)[0];
        a.BedAt = 9;
        loop.World.FirstOutbreakTick = 77;
        SimWorld back = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject(),
            loop.World.Config).World;
        Assert.Equal(9, back.Villagers.Single(x => x.Id == a.Id).BedAt);
        Assert.Equal(77UL, back.FirstOutbreakTick);

        a.BedAt = 0;
        loop.World.FirstOutbreakTick = null;
        SimWorld none = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject(),
            loop.World.Config).World;
        Assert.Null(none.FirstOutbreakTick);
        Assert.All(none.Villagers, v => Assert.Equal(0, v.BedAt));
    }

    // ---------------------------------------------------------------
    //  Step 3 — the beds
    // ---------------------------------------------------------------

    /// <summary>⭐ Kept apart (call 1): a fever bound for or lying in an infirmary bed passes to nobody under its roof; at home it does.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void AFeverInAnInfirmaryBedPassesToNobodysRoof(bool inABed, bool caught)
    {
        SimWorld world = Founded(Quiet(Config) with { FeverPassWeakOneIn = 1, FeverPassWellOneIn = 1 }).World;
        At(world, 3);
        Household home = world.Households.First(h => h.MemberIds.Count(id => world.FindVillager(id) is { Alive: true }) >= 2);
        Villager[] two = home.MemberIds.Select(id => world.FindVillager(id)!).Where(v => v.Alive).Take(2).ToArray();
        world.GiveAFever(two[0]);
        two[0].BedAt = inABed ? 99 : 0;
        ADay(world);
        Assert.Equal(caught, two[1].FeverDay > 0);
    }

    /// <summary>⭐ A fever within reach of a staffed infirmary with a bed free goes there, lies down there, and is tended there.</summary>
    [Fact]
    public void AFeverGoesToTheInfirmaryAndIsTendedAsTheyLieDown()
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(Quiet(Config) with { FeverDays = 40 }, log);
        SimWorld world = loop.World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world, remedies: 3);
        At(world, 7);
        world.FirstIllnessTick = world.Tick - (ulong)world.Config.TicksPerYear;
        Villager ada = Living(world).First(v => v.Id != herbalist.Id && v.HouseholdId != herbalist.HouseholdId
            && world.TravelCost.TicksBetween(infirmary.Tile, world.HouseholdOf(v).HomeTile!.Value) <= world.InfirmaryReachTicks);
        world.GiveAFever(ada);
        for (int t = 0; t < world.Config.TicksPerDay * 12 && ada.TendedBy == 0; t++)
        {
            loop.StepOnce();
        }

        Assert.Equal(infirmary.Id, ada.BedAt);
        Assert.Equal(VillagerState.SickInBed, ada.State);
        Assert.Equal(infirmary.Tile, ada.Tile);
        Assert.Equal(infirmary.Position, world.RestingPoint(ada));
        Assert.Equal(herbalist.Id, ada.TendedBy);
        Assert.Equal(2, infirmary.Store[Goods.Remedy]);
        Assert.Contains(log.Entries, e => e.Message.StartsWith($"{ada.FullName} has gone to {infirmary.Name} with a fever.", StringComparison.Ordinal));
        Assert.Contains(log.Entries, e => e.Message.StartsWith($"{herbalist.FullName} is tending {ada.FullName} at {infirmary.Name}.", StringComparison.Ordinal));
        Assert.Contains("in a bed at the infirmary", world.HealthNoteFor(ada), StringComparison.Ordinal);
    }

    /// <summary>Several at once (call 1): everyone lying untended in its beds is tended at one sitting, the weak first while remedies last.</summary>
    [Theory]
    [InlineData(3, 3)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    public void TheHerbalistTendsEveryoneInTheBedsAtOnce(int remedies, int tended)
    {
        SimLoop loop = Founded(Quiet(Config) with { FeverDays = 40 });
        SimWorld world = loop.World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world, remedies);
        At(world, 7);
        infirmary.Store.Add(Goods.Firewood, 20); // warm, so nobody walks out to a fire
        Villager[] sick = Living(world).Where(v => v.Id != herbalist.Id).Take(3).ToArray();
        foreach (Villager v in sick)
        {
            // Fed and past the founding's stagger, so nothing but the bed holds them (the restock and `Rhythm` would get them up).
            world.HouseholdOf(v).Stockpile.Add(Goods.Produce, 200);
            world.HouseholdOf(v).Stockpile.Add(Goods.Firewood, 30);
            v.Rhythm = 0;
            world.GiveAFever(v);
            v.BedAt = infirmary.Id;
            v.State = VillagerState.SickInBed;
            v.ActionTicksRemaining = 1000;
            v.Position = infirmary.Position;
        }

        sick[2].PlainSeasons = 12; // the one weak patient — the first tended when there is a single remedy
        sick[2].PlainOn = FoodGroup.Forage;
        herbalist.Position = infirmary.Position;
        herbalist.Rhythm = 0;
        herbalist.State = VillagerState.WaitingAtTheHut;
        herbalist.ActionTicksRemaining = 0;
        StepDays(loop, 1);
        Assert.Equal(tended, sick.Count(v => v.TendedBy == herbalist.Id));
        if (remedies == 1)
        {
            Assert.Equal(herbalist.Id, sick[2].TendedBy);
        }

        Assert.Equal(0, herbalist.Carried[Goods.Remedy]);
    }

    /// <summary>Who gets a bed (call 4): out of reach of home, the beds full, or nobody keeping it — home, as piece 2 has it.</summary>
    [Theory]
    [InlineData("free", true)]
    [InlineData("full", false)]
    [InlineData("unkept", false)]
    [InlineData("too far", false)]
    [InlineData("not fevered", false)]
    public void ABedOnlyWhenFreeKeptAndInReach(string pose, bool bed)
    {
        SimConfig config = Quiet(Config) with { InfirmaryBeds = pose == "full" ? 1 : 6, FeverCrisisDay = pose == "too far" ? 3 : 5 };
        SimWorld world = Founded(config).World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world);
        At(world, 3);
        Villager ada = Living(world).OrderByDescending(v => world.TravelCost.TicksBetween(infirmary.Tile, world.HouseholdOf(v).HomeTile!.Value))
            .First(v => v.Id != herbalist.Id);
        int walk = world.TravelCost.TicksBetween(infirmary.Tile, world.HouseholdOf(ada).HomeTile!.Value);
        if (pose == "too far")
        {
            Assert.True(walk > world.InfirmaryReachTicks, $"the pose wants a home beyond one day ({walk} ticks)");
        }
        else
        {
            world = Founded(config with { FeverCrisisDay = 40, FeverDays = 40 }).World;
            (infirmary, herbalist) = RaiseAnInfirmary(world);
            At(world, 3);
            ada = Living(world).First(v => v.Id != herbalist.Id);
        }

        if (pose != "not fevered")
        {
            world.GiveAFever(ada);
        }

        if (pose == "full")
        {
            Living(world).First(v => v.Id != ada.Id && v.Id != herbalist.Id).BedAt = infirmary.Id;
        }

        if (pose == "unkept")
        {
            infirmary.WorkerIds.Clear();
        }

        Assert.Equal(bed, world.TakeAnInfirmaryBed(ada));
        Assert.Equal(bed ? infirmary.Id : 0, ada.BedAt);
    }

    /// <summary>A herbalist's visit and a housemate's fetch leave a patient in an infirmary bed to its own herbalist.</summary>
    [Fact]
    public void NobodyVisitsOrFetchesForSomeoneInABed()
    {
        SimLoop loop = Founded(Quiet(Config) with { FeverDays = 40 });
        SimWorld world = loop.World;
        Workplace hut = HerbalistTests.RaiseAHut(world);
        hut.Store.Receive(Goods.Remedy, 5);
        Villager herbalist = world.Villagers.Single(v => v.WorkplaceId == hut.Id);
        At(world, 7);
        Villager ada = Living(world).First(v => v.HouseholdId != herbalist.HouseholdId);
        world.GiveAFever(ada);
        ada.BedAt = 4242; // a bed somewhere (no such building: the herbalist must still leave them be)
        StepDays(loop, 3);
        Assert.True(world.Villagers.All(v => v.TendingWhom != ada.Id), "someone set off for a patient in a bed");
        Assert.Equal(0, ada.TendedBy);
    }

    /// <summary>Up from a bed at the infirmary, the bed is given up — they walk home; a fever that breaks on the way sends them home.</summary>
    [Fact]
    public void TheBedIsGivenUpWhenTheFeverBreaks()
    {
        SimLoop loop = Founded(Quiet(Config));
        SimWorld world = loop.World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world);
        At(world, 3);
        Villager ada = Living(world).First(v => v.Id != herbalist.Id);
        world.GiveAFever(ada);
        ada.BedAt = infirmary.Id;
        ada.FeverDay = world.Config.FeverDays;
        ADay(world);
        Assert.Equal((0, 0), (ada.FeverDay, ada.BedAt));
    }

    /// <summary>Their bed's days lain, they get up and give the bed back — the next walk is home.</summary>
    [Fact]
    public void TheBedIsGivenUpWhenTheyGetUp()
    {
        SimLoop loop = Founded(Quiet(Config));
        SimWorld world = loop.World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world);
        At(world, 3);
        infirmary.Store.Add(Goods.Firewood, 20);
        Villager ada = Living(world).First(v => v.Id != herbalist.Id);
        world.HouseholdOf(ada).Stockpile.Add(Goods.Produce, 200);
        ada.Rhythm = 0;
        ada.BedAt = infirmary.Id;
        ada.State = VillagerState.SickInBed;
        ada.SickDays = 1;
        ada.ActionTicksRemaining = 1;
        ada.Position = infirmary.Position;
        loop.StepOnce();
        loop.StepOnce();
        Assert.NotEqual(VillagerState.SickInBed, ada.State);
        Assert.Equal(0, ada.BedAt);
        Assert.Equal(world.HomePoint(ada), world.RestingPoint(ada));
    }

    // ---------------------------------------------------------------
    //  The split (Joe's call 11, D987) — the hut the herbs, the infirmary the beds
    // ---------------------------------------------------------------

    /// <summary>What it fetches from a hut: up to a remedy a bed, never more than half the hut's shelf (rounded up).</summary>
    [Theory]
    [InlineData(0, 8, 4)]
    [InlineData(0, 20, 6)]
    [InlineData(4, 8, 2)]
    [InlineData(6, 8, 0)]
    [InlineData(0, 1, 1)]
    [InlineData(0, 0, 0)]
    public void ItTakesUpToABedsWorthAndNeverMoreThanHalf(int atTheInfirmary, int atTheHut, int taken)
    {
        SimWorld world = Founded().World;
        (Workplace infirmary, _) = RaiseAnInfirmary(world, atTheInfirmary);
        Workplace hut = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);
        hut.Store.Receive(Goods.Remedy, atTheHut);
        Assert.Equal(taken, world.RemediesToStockFrom(infirmary, hut));
    }

    /// <summary>⭐ Its herbalist walks to the hut, takes the remedies and shelves them at the infirmary — the hut keeps the rest.</summary>
    [Fact]
    public void ItIsStockedFromAHut()
    {
        SimLoop loop = Founded(Quiet(Config));
        SimWorld world = loop.World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world);
        Workplace hut = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);
        hut.Store.Receive(Goods.Remedy, 8);
        At(world, 1);
        var seen = new HashSet<VillagerState>();
        for (int t = 0; t < world.Config.TicksPerDay * 12 && infirmary.Store[Goods.Remedy] < 4; t++)
        {
            loop.StepOnce();
            seen.Add(herbalist.State);
        }

        Assert.Equal(4, infirmary.Store[Goods.Remedy]);
        Assert.Equal(4, hut.Store[Goods.Remedy]);
        Assert.Contains(VillagerState.StockingTheBeds, seen);
        Assert.Equal(0, herbalist.Carried[Goods.Remedy]);
    }

    /// <summary>⭐ It gathers and makes nothing: herbs on its shelf stay herbs, and its herbalist never walks out to the woods.</summary>
    [Fact]
    public void AnInfirmaryGathersAndMakesNothing()
    {
        SimLoop loop = Founded(Quiet(Config));
        SimWorld world = loop.World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world);
        infirmary.Store.Receive(Goods.Herbs, 10);
        At(world, 1);
        for (int t = 0; t < world.Config.TicksPerDay * 6; t++)
        {
            loop.StepOnce();
            Assert.DoesNotContain(herbalist.State, new[] { VillagerState.WalkingToTheHerbs, VillagerState.GatheringHerbs, VillagerState.TravelingToABatch, VillagerState.WorkingABatch });
            Assert.Null(herbalist.BatchTrade);
        }

        Assert.Equal((10, 0), (infirmary.Store[Goods.Herbs], infirmary.Store[Goods.Remedy]));
        Assert.Equal(0, world.HerbsAGatherAt(infirmary));
    }

    /// <summary>The hut keeps the visits and the fetch: an infirmary's herbalist leaves a fever at home to them, and no housemate fetches from its shelf.</summary>
    [Fact]
    public void NobodyIsVisitedFromOrFetchesFromAnInfirmary()
    {
        SimLoop loop = Founded(Quiet(Config) with { FeverDays = 40, InfirmaryBeds = 1 });
        SimWorld world = loop.World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world, remedies: 5);
        At(world, 7);
        Villager other = Living(world).First(v => v.Id != herbalist.Id);
        other.BedAt = infirmary.Id; // the one bed taken
        Villager ada = Living(world).First(v => v.Id != herbalist.Id && v.Id != other.Id && v.HouseholdId != herbalist.HouseholdId);
        world.GiveAFever(ada);
        StepDays(loop, 3);
        Assert.Equal(0, ada.BedAt);
        Assert.True(world.Villagers.All(v => v.TendingWhom != ada.Id), "someone set off for a fever at home from the infirmary");
        Assert.Equal(0, ada.TendedBy);
    }

    /// <summary>Warm while its herbalist is seated and its pile holds wood (the tavern's stove); a hut is not.</summary>
    [Fact]
    public void TheInfirmaryIsWarmWhileKept()
    {
        SimWorld world = Founded().World;
        (Workplace infirmary, _) = RaiseAnInfirmary(world);
        infirmary.Store.Add(Goods.Firewood, 3);
        Assert.Equal(Shelter.Fire, world.ShelterAt(infirmary.Tile));
        infirmary.WorkerIds.Clear();
        Assert.Equal(Shelter.Roof, world.ShelterAt(infirmary.Tile));
    }

    // ---------------------------------------------------------------
    //  Step 4 — the words
    // ---------------------------------------------------------------

    /// <summary>The stone says where, and why the infirmary did not save them: an empty shelf, or its beds full.</summary>
    [Fact]
    public void TheEpitaphSaysWhereAndWhy()
    {
        SimWorld world = Founded(Quiet(Config) with { InfirmaryBeds = 1 }).World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world);
        At(world, 3);
        Villager[] v = Living(world).Where(x => x.Id != herbalist.Id).ToArray();
        world.GiveAFever(v[0]);
        v[0].BedAt = infirmary.Id;
        v[0].State = VillagerState.SickInBed;
        Assert.Contains(", in the infirmary. ", world.FeverEpitaph(v[0]), StringComparison.Ordinal);
        Assert.EndsWith(" There were no remedies left on its shelf.", world.FeverEpitaph(v[0]), StringComparison.Ordinal);

        Villager turned = v.First(x => x.Id != v[0].Id
            && world.TravelCost.TicksBetween(infirmary.Tile, world.HouseholdOf(x).HomeTile!.Value) <= world.InfirmaryReachTicks);
        world.GiveAFever(turned);
        turned.State = VillagerState.SickInBed;
        Assert.Contains(", in bed.", world.FeverEpitaph(turned), StringComparison.Ordinal);
        Assert.EndsWith($" The beds at {infirmary.Name} were full.", world.FeverEpitaph(turned), StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ A GOLDEN THAT REACHES THE BEDS (`health.md §7.7` step 6; Phase 6 gate item 2): a winter's fevers in a village with an
    /// infirmary — the walk there, the beds, the herbalist tending them at one sitting — where every other golden is a village that
    /// never builds one. Without the infirmary the same village hashes otherwise: teeth both ways.
    /// </summary>
    [Fact]
    public void TheGoldenThatSeesABed()
    {
        (ulong Hash, int Beds, int Tended) on = TheBedsGoldensVillage(infirmary: true);
        Assert.True(on.Beds > 0, "nobody lay in a bed at the infirmary");
        Assert.True(on.Tended > 0, "nobody was tended there");
        Assert.Equal(on, TheBedsGoldensVillage(infirmary: true));
        Assert.NotEqual(on.Hash, TheBedsGoldensVillage(infirmary: false).Hash);
        Assert.Equal(BedsGoldenHash, on.Hash);
    }

    private const ulong BedsGoldenHash = 1032272557152648133UL; // 16347311977402225733 until the minstrel (D1324, `minstrels-and-bonfire.md §10`): with the shipped switch on, everybody's surname and parents are in the fingerprint — what a name fits is now read by the sim. ⭐ PROVEN BY ABLATION: both switches off, the old value passes; the fire's alone moves nothing; with the surnames alone unmixed the old value passes, so nothing is played differently. Before that 4519638602562029985 until the economy review's C1 (D1292, `economy-review.md`): a shipped game founds with handcarts' limit at 10 and the drinks' at 150, and the limits are hashed (D697) — ⭐ PROVEN BY ABLATION: with the starting limits back (handcarts 50, ale, cider, perry and mead 50, planks 300, roof tiles 200) the old value passes, the tavern's stock, the honey and the milk's cap left in; 17512832392024590585 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; 4958772063338663744 until the wool coat's starting limit (W10 step 4, D1042: 50, hashed) — ablated (the one line out of the data) it gives this one back exactly; 17613773263084639082 until wool's starting limit (W10 step 3, D1041: 50, hashed) — ablated (the one line out of the data) it gives this one back exactly; 13604188575185157881 until fever from outside and the founders' chest (D990) — ablated (`founders_remedies` 0 and `fever_arrives_people` 0 in the data) it gives this one back exactly; 9150096849919902749 until the split (Joe's call 11, D987): the infirmary's herbalist no longer gathers, makes or visits homes — a change of behaviour, re-taken

    /// <summary>The shipped config's fever, a stocked infirmary (or none) beside the founding, three fevers given in a second winter, twenty days.</summary>
    private static (ulong Hash, int Beds, int Tended) TheBedsGoldensVillage(bool infirmary)
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load() with { Seed = 7 }, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace? bed = null;
        Villager? herbalist = null;
        if (infirmary)
        {
            (bed, herbalist) = RaiseAnInfirmary(world, remedies: 6);
            bed.Store.Add(Goods.Firewood, 20);
        }

        At(world, 7);
        world.FirstIllnessTick ??= 0UL;
        var lain = new HashSet<int>();
        var tended = new HashSet<int>();
        foreach (Villager v in Living(world).Where(v => v.Id != herbalist?.Id).Take(3))
        {
            world.GiveAFever(v);
        }

        for (int t = 0; t < world.Config.TicksPerDay * 20; t++)
        {
            loop.StepOnce();
            foreach (Villager v in world.Villagers)
            {
                if (bed is not null && v.BedAt == bed.Id && v.State == VillagerState.SickInBed)
                {
                    lain.Add(v.Id);
                    if (v.TendedBy == herbalist!.Id)
                    {
                        tended.Add(v.Id);
                    }
                }
            }
        }

        return (StateHash.Compute(world), lain.Count, tended.Count);
    }

    /// <summary>The person's own words say where they are: the walk there, and the bed.</summary>
    [Fact]
    public void TheirWordsSayTheInfirmary()
    {
        SimWorld world = Founded().World;
        Villager ada = Living(world)[0];
        ada.BedAt = 7;
        ada.State = VillagerState.TravelingHome;
        Assert.Equal("walking to the infirmary with a fever", ada.DescribeState());
        ada.State = VillagerState.SickInBed;
        Assert.Equal("ill in bed at the infirmary", ada.DescribeState());
        ada.BedAt = 0;
        Assert.Equal("ill in bed", ada.DescribeState());
        ada.State = VillagerState.StockingTheBeds;
        Assert.Equal("walking to the herbalist's hut for the infirmary's remedies", ada.DescribeState());
    }

    /// <summary>
    /// 🐞 An infirmary is never idle for want of herbs (D992): it makes nothing since the split, so the batch's reasons are not its —
    /// every infirmary wore the idle ring all the time. A hut with no herbs still says why.
    /// </summary>
    [Fact]
    public void AnInfirmaryIsNeverIdleForWantOfHerbs()
    {
        SimWorld world = Founded().World;
        (Workplace infirmary, _) = RaiseAnInfirmary(world);
        Assert.Null(world.IdleNote(infirmary));
        Workplace hut = HerbalistTests.RaiseAHut(world);
        hut.WorkerIds.Clear();
        hut.WorkerIds.Add(world.Villagers.First(v => v.Alive && v.WorkplaceId != infirmary.Id).Id);
        Assert.NotNull(world.WhyTheBatchWaits(hut));
    }

    /// <summary>The infirmary's card counts its beds before the hut's lines.</summary>
    [Fact]
    public void TheCardCountsTheBeds()
    {
        SimWorld world = Founded().World;
        (Workplace infirmary, Villager herbalist) = RaiseAnInfirmary(world);
        Assert.StartsWith("All six beds free. No herbalist's hut keeps it in remedies. ", world.SayTheHerbalistsHut(infirmary).Sentence, StringComparison.Ordinal);
        Assert.Contains("keeps the beds.", world.SayTheHerbalistsHut(infirmary).Sentence, StringComparison.Ordinal);
        Living(world).First(v => v.Id != herbalist.Id).BedAt = infirmary.Id;
        Assert.StartsWith("One of six beds taken. ", world.SayTheHerbalistsHut(infirmary).Sentence, StringComparison.Ordinal);
        Workplace hut = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);
        Assert.DoesNotContain("beds", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
        Assert.DoesNotContain("No herbalist's hut", world.SayTheHerbalistsHut(infirmary).Sentence, StringComparison.Ordinal);
        Assert.DoesNotContain("No woods", world.SayTheHerbalistsHut(infirmary).Sentence, StringComparison.Ordinal);

        At(world, 3);
        Assert.Contains("The stove is cold", world.SayTheHerbalistsHut(infirmary).Sentence, StringComparison.Ordinal);
        infirmary.Store.Add(Goods.Firewood, 3);
        Assert.DoesNotContain("stove", world.SayTheHerbalistsHut(infirmary).Sentence, StringComparison.Ordinal);
    }
}

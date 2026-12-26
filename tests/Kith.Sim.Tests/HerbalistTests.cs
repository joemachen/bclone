using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐ W6 piece 2, steps 2–3 (`specs/health.md §6.2–6.3`, D954): herbs and the remedy, kept at the hut; the herbalist's hut, learned
/// at the first illness, 2×2, one herbalist wanted all year and never stood down; the herbalist's year — herbs home, a remedy while
/// there are herbs and room, herbs gathered spring to autumn in the ring, a laborer between.
/// </summary>
public sealed class HerbalistTests
{
    /// <summary>The fixture village with the shipped fever on (the fixture keeps it off, D955).</summary>
    private static SimConfig Config => VillageFixtures.Village with { FeverDays = 10 };

    private static SimLoop Founded(SimConfig? config = null) => SimFactory.CreatePhase0(config ?? Config, new InMemoryLogSink());

    /// <summary>A herbalist's hut raised outright beside the founding, the village having known herbalism since Year 1.</summary>
    internal static Workplace RaiseAHut(SimWorld world)
    {
        world.FirstIllnessTick ??= 0UL;
        Workplace hut = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);

        // Its seat taken by a pinned hand — a founding has none to spare, so the labour pass would take the seat back (the
        // groundskeeper's pose, `CemeteryTests.Keep`).
        world.VillageSharesOutWork = false;
        Villager hand = world.Villagers.First(v => v.Alive && v.CanTakeAJob);
        foreach (Workplace other in world.Workplaces)
        {
            other.WorkerIds.Remove(hand.Id);
        }

        hut.WorkerIds.Add(hand.Id);
        hand.WorkplaceId = hut.Id;
        hand.PinnedTrade = JobKind.Herbalist;
        return hut;
    }

    /// <summary>A world posed at the first tick of <paramref name="season"/> (0 spring … 3 winter).</summary>
    private static void At(SimWorld world, int season) =>
        world.Tick = (ulong)world.Config.TicksPerDay * (ulong)world.Config.DaysPerSeason * (ulong)season;

    // ---------------------------------------------------------------
    //  Step 2 — herbs and the remedy
    // ---------------------------------------------------------------

    /// <summary>⭐ Herbs and remedy are goods, not food, and kept at the hut: no store building takes either.</summary>
    [Fact]
    public void HerbsAndTheRemedyAreKeptAtTheHut()
    {
        SimWorld world = Founded().World;
        foreach (Goods g in new[] { Goods.Herbs, Goods.Remedy })
        {
            GoodRow row = world.GoodsCatalog[g];
            Assert.Equal(new[] { StoreKind.Hut }, row.StoredBy);
            Assert.DoesNotContain(g, world.GoodsCatalog.EdibleGoods);
            Assert.All(world.StoreBuildings, s => Assert.False(s.Accepts(g), $"{s.Name} would take {row.Name}"));
        }

        Assert.Equal(("herbs", "remedy"), (world.GoodsCatalog.NameOf(Goods.Herbs), world.GoodsCatalog.NameOf(Goods.Remedy)));
    }

    /// <summary>The remedy is made on W1's batch row: two herbs in, one remedy out, no firing, both kept at the hut.</summary>
    [Fact]
    public void TheRemedyIsMadeOnTheBatchRowKeptAtTheHut()
    {
        SimWorld world = Founded(ShippedConfig.Load()).World;
        BatchRow row = Assert.Single(world.Batches.Rows, r => r.Trade == JobKind.Herbalist);
        Assert.True(row.KeptAtTheHut);
        Assert.Equal((Goods.Herbs, 2, Goods.Remedy, 1, 0), (row.Input, row.InputPerBatch, row.Output, row.OutputPerBatch, row.Firing));
        Assert.Equal((BatchHands.EverySeatAllYear, false), (row.Hands, row.StandsDownInFamine));
    }

    /// <summary>Joe's numbers ship (D954): the hut 20 logs and 5 stone, 2×2, one seat; 4 herbs a gather, 2 a remedy; 10 and 20.</summary>
    [Fact]
    public void JoesNumbersShip()
    {
        SimConfig c = ShippedConfig.Load();
        BuildingRow hut = Founded(c).World.BuildingsCatalog[BuildingKind.HerbalistsHut]!;
        Assert.Equal((2, 2, 1), (hut.ExtentWidth, hut.ExtentHeight, hut.Seats));
        Assert.Equal((20, 5), (c.HerbalistsHutLogs, c.HerbalistsHutStone));
        Assert.Equal((4, 2), (c.HerbsPerGather, c.HerbsPerRemedy));
        Assert.Equal((20, 10), (c.StartingStockLimits["herbs"], c.StartingStockLimits["remedy"]));
    }

    // ---------------------------------------------------------------
    //  Step 3 — the hut, learned at the first illness
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The hut is learned at the village's first illness (Joe's call 5), with its moment, once — and with fever off it never is
    /// (nothing for it to answer).
    /// </summary>
    [Fact]
    public void TheHutIsLearnedAtTheFirstIllness()
    {
        SimWorld world = Founded().World;
        Assert.Equal(SimWorld.NobodyHasBeenIllYet, world.WhyNotYet(BuildingKind.HerbalistsHut));
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        world.GiveAFever(v[0]);
        Assert.Null(world.WhyNotYet(BuildingKind.HerbalistsHut));
        world.GiveAFever(v[1]);
        Assert.Single(world.Moments, m => m.Title == "The first illness");

        SimWorld off = Founded(Config with { FeverDays = 0 }).World;
        Villager a = off.Villagers.First(x => x.Alive);
        a.PlainSeasons = 12;
        off.SayTheyFellIll(a);
        Assert.Equal(SimWorld.NobodyHasBeenIllYet, off.WhyNotYet(BuildingKind.HerbalistsHut));
    }

    /// <summary>Herbs and remedy are known with the hut — the limits panel does not list them before.</summary>
    [Fact]
    public void HerbsAndTheRemedyAreKnownWithTheHut()
    {
        SimWorld world = Founded().World;
        Assert.False(world.KnowsOf(Goods.Herbs));
        Assert.False(world.KnowsOf(Goods.Remedy));
        world.FirstIllnessTick = 0;
        Assert.True(world.KnowsOf(Goods.Herbs));
        Assert.True(world.KnowsOf(Goods.Remedy));
    }

    /// <summary>
    /// ⭐ One herbalist a standing hut, all year — with no herbs and a full shelf, and ⛔ in a famine too (Joe's call 8: a need, not a
    /// comfort).
    /// </summary>
    [Fact]
    public void TheVillageWantsOneHerbalistAHutAllYearAndInAFamine()
    {
        SimWorld world = Founded().World;
        Assert.Equal(0, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Herbalist)!));
        Workplace hut = RaiseAHut(world);
        Assert.Equal(1, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Herbalist)!));
        hut.Store.Receive(Goods.Remedy, 50);
        Assert.Equal(1, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Herbalist)!));

        // a famine: every granary emptied
        foreach (StoreBuilding s in world.StoreBuildings)
        {
            foreach (Goods g in world.GoodsCatalog.EdibleGoods)
            {
                s.Store.TryTake(g, s.Store[g]);
            }
        }

        Assert.True(LabourQuota.VillageIsShortOfFood(world));
        Assert.Equal(1, LabourQuota.BatchHandsWanted(world, world.Batches.For(JobKind.Herbalist)!));
    }

    // ---------------------------------------------------------------
    //  Step 3 — the herbalist's year
    // ---------------------------------------------------------------

    /// <summary>⭐ In spring the herbalist gathers herbs in the ring and puts them on the hut's shelf, and nobody carries them away.</summary>
    [Fact]
    public void AHerbalistGathersHerbsAndShelvesThemAtTheHut()
    {
        SimLoop loop = Founded();
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        Assert.True(world.HerbsAGatherAt(hut) > 0, "the hut's ring has no woods");
        bool gathering = false;
        for (int t = 0; t < world.Config.TicksPerDay * 20; t++)
        {
            loop.StepOnce();
            gathering |= world.Villagers.Any(x => x.State == VillagerState.GatheringHerbs);
        }

        Assert.True(gathering, "nobody was seen gathering herbs");
        Assert.True(hut.Store[Goods.Herbs] + hut.Store[Goods.Remedy] > 0, "nothing on the hut's shelf");
        Assert.All(world.StoreBuildings, s => Assert.Equal((0, 0), (s.Store[Goods.Herbs], s.Store[Goods.Remedy])));
    }

    /// <summary>⭐ With herbs on the shelf the herbalist makes remedies there — two herbs a remedy — onto the same shelf.</summary>
    [Fact]
    public void AHerbalistMakesRemediesFromTheShelfsHerbs()
    {
        SimLoop loop = Founded();
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        hut.Store.Receive(Goods.Herbs, 10);
        for (int t = 0; t < world.Config.TicksPerDay * 30 && hut.Store[Goods.Remedy] < 5; t++)
        {
            loop.StepOnce();
        }

        Assert.Equal(5, hut.Store[Goods.Remedy]);
        Assert.Equal(0, world.InStores(Goods.Remedy));  // on the hut's shelf, nowhere else
    }

    /// <summary>The shelf stops at the player's limit, and says why; and with no herbs the hut says what a remedy wants.</summary>
    [Fact]
    public void TheShelfStopsAtTheLimitAndSaysWhy()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        world.StockLimits.Set(Goods.Remedy, 10);
        Assert.Equal($"Nothing to make — {hut.Name} holds 0 herbs, and a remedy takes 2.", world.WhyTheBatchWaits(hut));
        hut.Store.Receive(Goods.Herbs, 40);
        Assert.Null(world.WhyTheBatchWaits(hut));
        hut.Store.Receive(Goods.Remedy, world.StockLimits.For(Goods.Remedy)!.Value);
        Assert.StartsWith("Nothing to make — you asked the village to keep 10 remedy", world.WhyTheBatchWaits(hut), StringComparison.Ordinal);
    }

    /// <summary>No fever starts on its own: a test gives the fevers it wants.</summary>
    private static SimConfig NoFeverStarts(SimConfig c) => c with { FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0 };

    /// <summary>Three days stepped: the ticks the herbalist spent waiting at the hut (and where), and those spent helping out.</summary>
    private static (int Waiting, int WaitingAway, int HelpingOut) ThreeDaysOf(SimLoop loop, Workplace hut)
    {
        SimWorld world = loop.World;
        Villager herbalist = world.Villagers.Single(x => x.Alive && x.WorkplaceId == hut.Id);
        int waiting = 0, away = 0, helping = 0;
        for (int t = 0; t < world.Config.TicksPerDay * 3; t++)
        {
            loop.StepOnce();
            if (herbalist.State == VillagerState.WaitingAtTheHut && herbalist.ActionTicksRemaining > 0)
            {
                waiting++;
                away += herbalist.Tile == hut.Tile ? 0 : 1;
            }

            helping += herbalist.WorkNote == BehaviorSystem.NothingForTheHerbalist ? 1 : 0;
        }

        return (waiting, away, helping);
    }

    /// <summary>
    /// ⭐ In winter, nothing to tend, shelve or make, the herbalist waits at the hut, ready — never a laborer between (Joe's call
    /// 13(a), D960: <i>"Yes, (a)"</i>).
    /// </summary>
    [Fact]
    public void InWinterTheHerbalistWaitsAtTheHut()
    {
        SimLoop loop = Founded(NoFeverStarts(Config));
        Workplace hut = RaiseAHut(loop.World);
        At(loop.World, 3);
        (int waiting, int away, int helping) = ThreeDaysOf(loop, hut);
        Assert.True(waiting > 0, "never waited at the hut");
        Assert.Equal(0, away);
        Assert.Equal(0, helping);
    }

    /// <summary>
    /// Out of winter, with nothing on the shelf to make and no herbs wanted, the herbalist helps out — a laborer between, call 8 —
    /// and the card says why; and in a winter with fever off, as before call 13.
    /// </summary>
    [Theory]
    [InlineData(1, 10)]
    [InlineData(3, 0)]
    public void OtherwiseTheHerbalistHelpsOut(int season, int feverDays)
    {
        SimLoop loop = Founded(NoFeverStarts(Config) with { FeverDays = feverDays });
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        world.StockLimits.Set(Goods.Herbs, 20);
        world.StockLimits.Set(Goods.Remedy, 10);
        hut.Store.Receive(Goods.Herbs, 20);
        hut.Store.Receive(Goods.Remedy, 10);
        At(world, season);
        Assert.True(world.LimitIsMet(Goods.Herbs) && world.LimitIsMet(Goods.Remedy), "the pose wants both shelves full");
        (int waiting, _, int helping) = ThreeDaysOf(loop, hut);
        Assert.Equal(0, waiting);
        Assert.True(helping > 0, "never helped out");
    }

    /// <summary>⭐ A fever begun while the herbalist waits is seen the next tick — the herbalist sets off for it at once (call 13).</summary>
    [Fact]
    public void AFeverBegunWhileTheHerbalistWaitsIsSeenAtOnce()
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(3, NoFeverStarts(Config));
        SimWorld world = loop.World;
        for (int t = 0; t < world.Config.TicksPerDay * 3 && !(herbalist.State == VillagerState.WaitingAtTheHut && herbalist.Tile == hut.Tile && herbalist.ActionTicksRemaining > 0); t++)
        {
            loop.StepOnce();
        }

        Assert.Equal(VillagerState.WaitingAtTheHut, herbalist.State);
        Villager ada = world.Villagers.First(x => x.Alive && x.Id != herbalist.Id);
        world.GiveAFever(ada);
        loop.StepOnce();
        Assert.Equal(ada.Id, herbalist.TendingWhom);
        Assert.Equal(VillagerState.WalkingToTheSick, herbalist.State);
    }

    // ---------------------------------------------------------------
    //  Step 4 — tending the sick
    // ---------------------------------------------------------------

    /// <summary>A village with a hut, its herbalist pinned, a shelf of <paramref name="remedies"/>, in a winter a year after its first illness.</summary>
    private static (SimLoop Loop, Workplace Hut, Villager Herbalist) Kept(int remedies, SimConfig? config = null)
    {
        SimLoop loop = Founded(config);
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        hut.Store.Receive(Goods.Remedy, remedies);
        At(world, 7);
        world.FirstIllnessTick = world.Tick - (ulong)world.Config.TicksPerYear;
        Villager herbalist = world.Villagers.Single(x => x.WorkplaceId == hut.Id);
        return (loop, hut, herbalist);
    }

    private static void StepDays(SimLoop loop, int days)
    {
        for (int t = 0; t < loop.World.Config.TicksPerDay * days; t++)
        {
            loop.StepOnce();
        }
    }

    /// <summary>
    /// ⭐ The herbalist takes a remedy from the shelf to a fevered patient's home and sits with them (Joe's call 6): tended, the
    /// fever is over well inside its ten days, and the log says who came.
    /// </summary>
    [Fact]
    public void AHerbalistTendsTheFeveredWithARemedy()
    {
        var log = new InMemoryLogSink();
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(3, Config with { FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0 });
        SimWorld world = loop.World;
        Villager ada = world.Villagers.First(x => x.Alive && x.Id != herbalist.Id);
        world.GiveAFever(ada);
        int days = 0;
        while (ada.TendedBy == 0 && days < 8)
        {
            StepDays(loop, 1);
            days++;
        }

        Assert.Equal(herbalist.Id, ada.TendedBy);
        Assert.True(world.IsTended(ada));
        Assert.Equal(2, hut.Store[Goods.Remedy]);
        int fevered = days;
        while (ada.FeverDay > 0 && fevered < 12)
        {
            StepDays(loop, 1);
            fevered++;
        }

        Assert.True(fevered < world.Config.FeverDays, $"tended on day {days}, and still fevered for {fevered} days");
        Assert.Equal(0, ada.TendedBy);
    }

    /// <summary>⭐ A tended patient never dies of it, weak or not, crisis or not; the untended one beside them may.</summary>
    [Fact]
    public void ATendedPatientNeverDiesOfIt()
    {
        SimWorld world = Founded(Config with { FeverKillOneIn = 1, FeverCrisisDay = 2, FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0, FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 }).World;
        At(world, 7);
        world.FirstIllnessTick = world.Tick - (ulong)world.Config.TicksPerYear;
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        foreach (Villager x in v.Take(2))
        {
            x.PlainSeasons = 12;
            x.PlainOn = FoodGroup.Forage;
            world.GiveAFever(x);
        }

        v[0].TendedBy = v[3].Id;
        world.Tick += (ulong)world.Config.TicksPerDay;
        new HealthSystem().Execute(world);
        Assert.True(v[0].Alive);
        Assert.False(v[1].Alive);
    }

    /// <summary>The weak are tended before the well, and with no remedy on the shelf nobody is.</summary>
    [Fact]
    public void TheWeakFirstAndNoRemedyNoTending()
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(1, Config with { FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0, FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 });
        SimWorld world = loop.World;
        // Nobody to send for any of them (call 16(a), D961): the herbalist's own housemate, and a household fevered through.
        Villager well = world.Villagers.First(x => x.Alive && x.Id != herbalist.Id && x.HouseholdId == herbalist.HouseholdId);
        Villager weak = world.Villagers.First(x => x.Alive && x.HouseholdId != herbalist.HouseholdId);
        Villager mate = world.Villagers.First(x => x.Alive && x.HouseholdId == weak.HouseholdId && x.Id != weak.Id);
        weak.PlainSeasons = 12;
        weak.PlainOn = FoodGroup.Forage;
        world.GiveAFever(well);
        world.GiveAFever(weak);
        world.GiveAFever(mate);

        // Up to nine days: their home is twenty ticks' walk from the hut, by the road round the woods.
        for (int d = 0; d < 9 && weak.TendedBy == 0; d++)
        {
            StepDays(loop, 1);
        }

        Assert.Equal(herbalist.Id, weak.TendedBy);
        Assert.Equal(0, well.TendedBy);
        Assert.Equal(0, mate.TendedBy);
        Assert.Equal(0, hut.Store[Goods.Remedy]);
        Assert.EndsWith("Nobody has tended them yet.", world.HealthNoteFor(well), StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  Call 16(a) — a remedy fetched from home (D961)
    // ---------------------------------------------------------------

    /// <summary>
    /// The fetch's village: no fever starts on its own, and a long one — the fixture's homes are twenty ticks from its hut, five
    /// days each way, so a ten-day fever breaks before a remedy is home.
    /// </summary>
    private static SimConfig LongFever => NoFeverStarts(Config) with { FeverDays = 40 };

    /// <summary>
    /// The herbalist out of it — fevered themselves, on the way to bed — so the one who goes is a housemate (in this fixture a free
    /// herbalist is always nearer, and overtakes: whoever is nearer goes).
    /// </summary>
    private static void BusyTheHerbalist(SimWorld world, Villager herbalist) => world.GiveAFever(herbalist);

    /// <summary>A household other than the herbalist's with two living grown-ups: one to fall ill, one to fetch.</summary>
    private static (Villager Patient, Villager Housemate) APair(SimWorld world, Villager herbalist)
    {
        Household home = world.Households.First(h => h.Id != herbalist.HouseholdId
            && h.MemberIds.Count(id => world.FindVillager(id) is { Alive: true, CanWork: true }) >= 2);
        Villager[] grown = home.MemberIds.Select(id => world.FindVillager(id)!).Where(v => v.Alive && v.CanWork).ToArray();
        return (grown[0], grown[1]);
    }

    /// <summary>Steps until <paramref name="done"/> or <paramref name="days"/> run out; the states <paramref name="watched"/> passed through.</summary>
    private static HashSet<VillagerState> StepUntil(SimLoop loop, Func<bool> done, int days, Villager watched)
    {
        var seen = new HashSet<VillagerState>();
        for (int t = 0; t < loop.World.Config.TicksPerDay * days && !done(); t++)
        {
            loop.StepOnce();
            seen.Add(watched.State);
        }

        return seen;
    }

    /// <summary>
    /// ⭐ A well housemate walks to the hut for a remedy and brings it home: the patient is tended by them, nothing left in a hand
    /// or a larder (Joe's call 16(a), D961: <i>"Yes, (a)"</i>) — the herbalist meanwhile
    /// fevered themselves.
    /// </summary>
    [Fact]
    public void AWellHousemateFetchesARemedyFromTheHut()
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(3, LongFever);
        SimWorld world = loop.World;
        (Villager ada, Villager tom) = APair(world, herbalist);
        BusyTheHerbalist(world, herbalist);
        world.GiveAFever(ada);
        HashSet<VillagerState> walked = StepUntil(loop, () => ada.TendedBy != 0, 16, tom);
        Assert.Equal(tom.Id, ada.TendedBy);
        Assert.Contains(VillagerState.FetchingARemedyForHome, walked);
        Assert.Contains(VillagerState.BringingARemedyHome, walked);
        Assert.True(hut.Store[Goods.Remedy] <= 2, $"{hut.Store[Goods.Remedy]} on the shelf: no remedy taken");
        Assert.Equal(0, tom.Carried[Goods.Remedy]);
        Assert.Equal(0, world.HouseholdOf(tom).Stockpile[Goods.Remedy]);
    }

    /// <summary>With nothing on any shelf nobody sets out — the errand waits for a remedy to fetch.</summary>
    [Fact]
    public void NobodyFetchesFromAnEmptyShelf()
    {
        (SimLoop loop, _, Villager herbalist) = Kept(0, LongFever);
        SimWorld world = loop.World;
        (Villager ada, Villager tom) = APair(world, herbalist);
        world.GiveAFever(ada);
        HashSet<VillagerState> walked = StepUntil(loop, () => false, 2, tom);
        Assert.DoesNotContain(VillagerState.FetchingARemedyForHome, walked);
        Assert.Equal(0, ada.TendedBy);
    }

    /// <summary>
    /// ⭐ The herbalist still visits a household with nobody to send — its grown-ups all fevered — one, then the next (call 16(a)).
    /// </summary>
    [Fact]
    public void TheHerbalistVisitsThoseWithNobodyToSend()
    {
        (SimLoop loop, _, Villager herbalist) = Kept(3, LongFever);
        SimWorld world = loop.World;
        (Villager ada, Villager tom) = APair(world, herbalist);
        world.GiveAFever(ada);
        world.GiveAFever(tom);
        // The first, then on to the second (the fixture's winter is cold enough that a long walk can kill the herbalist after).
        StepUntil(loop, () => ada.TendedBy != 0 || tom.TendedBy != 0, 16, herbalist);
        Villager first = ada.TendedBy != 0 ? ada : tom, second = first == ada ? tom : ada;
        Assert.Equal(herbalist.Id, first.TendedBy);
        StepUntil(loop, () => herbalist.TendingWhom == second.Id, 12, herbalist);
        Assert.Equal(second.Id, herbalist.TendingWhom);
    }

    /// <summary>
    /// ⛔ A remedy nobody needs by the time it is home goes back on the hut's shelf — never into a larder (D959's trap).
    /// </summary>
    [Fact]
    public void ARemedyNobodyNeedsGoesBackToTheShelf()
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(3, LongFever);
        SimWorld world = loop.World;
        (_, Villager tom) = APair(world, herbalist);
        Assert.True(hut.Store.TryTake(Goods.Remedy, 1));
        tom.Carried.Receive(Goods.Remedy, 1);
        StepUntil(loop, () => hut.Store[Goods.Remedy] == 3, 10, tom);
        Assert.Equal(3, hut.Store[Goods.Remedy]);
        Assert.Equal(0, tom.Carried[Goods.Remedy]);
        Assert.Equal(0, world.HouseholdOf(tom).Stockpile[Goods.Remedy]);
    }

    /// <summary>The log and the card say who went: <i>"Tom Fern walked to the herbalist's for a remedy for Ada Fern."</i></summary>
    [Fact]
    public void TheFetchIsSaid()
    {
        var log = new InMemoryLogSink();
        SimLoop loop = SimFactory.CreatePhase0(LongFever, log);
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        hut.Store.Receive(Goods.Remedy, 3);
        At(world, 7);
        world.FirstIllnessTick = world.Tick - (ulong)world.Config.TicksPerYear;
        Villager herbalist = world.Villagers.Single(x => x.WorkplaceId == hut.Id);
        (Villager ada, Villager tom) = APair(world, herbalist);
        BusyTheHerbalist(world, herbalist);
        world.GiveAFever(ada);
        StepUntil(loop, () => tom.State == VillagerState.FetchingARemedyForHome, 1, tom);
        Assert.EndsWith($"{tom.Name} has gone to the herbalist's for a remedy.", world.HealthNoteFor(ada), StringComparison.Ordinal);
        StepUntil(loop, () => ada.TendedBy != 0, 16, tom);
        string all = string.Join("\n", log.Entries.Select(e => e.Message));
        Assert.Contains($"{tom.FullName} walked to the herbalist's for a remedy for {ada.FullName}.", all, StringComparison.Ordinal);
        Assert.Contains($"{tom.FullName} brought {ada.FullName} a remedy from the herbalist's.", all, StringComparison.Ordinal);
    }

    /// <summary>⛔ A remedy in arms at a door is never put in a larder (D959's trap): it stays in hand, for the errand to take on.</summary>
    [Fact]
    public void ARemedyAtADoorIsNeverPutInTheLarder()
    {
        (SimLoop loop, _, Villager herbalist) = Kept(3, LongFever);
        SimWorld world = loop.World;
        (_, Villager tom) = APair(world, herbalist);
        tom.Carried.Receive(Goods.Remedy, 1);
        BehaviorSystem.UnloadAtHomeForTest(world, tom);
        Assert.Equal(1, tom.Carried[Goods.Remedy]);
        Assert.Equal(0, world.HouseholdOf(tom).Stockpile[Goods.Remedy]);
    }

    /// <summary>
    /// A fetch broken off gives up its claim, so it is asked again — a stale claim would leave the patient to nobody, the
    /// fetcher's own included.
    /// </summary>
    [Fact]
    public void AFetchBrokenOffIsAskedAgain()
    {
        (SimLoop loop, _, Villager herbalist) = Kept(3, LongFever);
        SimWorld world = loop.World;
        BusyTheHerbalist(world, herbalist);
        (Villager ada, Villager tom) = APair(world, herbalist);
        world.GiveAFever(ada);
        tom.TendingWhom = ada.Id;
        tom.State = VillagerState.Resting;
        StepUntil(loop, () => tom.State == VillagerState.FetchingARemedyForHome, 2, tom);
        Assert.Equal(VillagerState.FetchingARemedyForHome, tom.State);
        Assert.Equal(ada.Id, tom.TendingWhom);
    }

    /// <summary>A remedy on its way home counts against the remedy limit, as the shelf does (`HeldAgainstItsLimit`).</summary>
    [Fact]
    public void ARemedyOnItsWayHomeCountsAgainstTheLimit()
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(3, LongFever);
        SimWorld world = loop.World;
        (_, Villager tom) = APair(world, herbalist);
        Assert.True(hut.Store.TryTake(Goods.Remedy, 1));
        tom.Carried.Receive(Goods.Remedy, 1);
        tom.State = VillagerState.BringingARemedyHome;
        Assert.Equal(3, world.HeldAgainstItsLimit(Goods.Remedy));
    }

    /// <summary>The posed village that fetches: the herbalist at their own housemate's bedside, a housemate sent for another's.</summary>
    private static (ulong Hash, int TendedByTom) TheFetchGoldensVillage()
    {
        (SimLoop loop, _, Villager herbalist) = Kept(3, LongFever);
        SimWorld world = loop.World;
        BusyTheHerbalist(world, herbalist);
        (Villager ada, Villager tom) = APair(world, herbalist);
        world.GiveAFever(ada);
        StepDays(loop, 16);
        return (Kith.Sim.Determinism.StateHash.Compute(world), ada.TendedBy == tom.Id ? 1 : 0);
    }

    private const ulong FetchGoldenHash = 15180607423181680216UL; // 8111712902329281696 until houses off fences and other buildings' ground, the founding forester's wood outside the founders' homes (D1355; proved by ablation: every new condition off gives the old number). 5599661790045561756 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; taken at D961: the posed village, a remedy fetched from home

    /// <summary>⭐ A golden that reaches a remedy fetched from home (call 16(a), D961) — the fever golden's herbalist always claims first.</summary>
    [Fact]
    public void TheGoldenThatSeesARemedyFetched()
    {
        var run = TheFetchGoldensVillage();
        Assert.Equal(1, run.TendedByTom);
        Assert.Equal(run, TheFetchGoldensVillage());
        Assert.Equal(FetchGoldenHash, run.Hash);
    }

    /// <summary>The card says who tended them and when they will be up; and someone on the way says so.</summary>
    [Fact]
    public void TheCardSaysWhoCame()
    {
        SimWorld world = Founded().World;
        At(world, 3);
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        world.GiveAFever(v[0]);
        v[1].TendingWhom = v[0].Id;
        Assert.EndsWith($"{v[1].Name} has gone to the herbalist's for a remedy.", world.HealthNoteFor(v[0]), StringComparison.Ordinal);
        Assert.EndsWith($" {v[1].Name} was still on the road with a remedy.", world.FeverEpitaph(v[0]), StringComparison.Ordinal);
        world.FirstIllnessTick ??= 0UL;
        v[1].WorkplaceId = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut).Id;
        Assert.EndsWith($"{v[1].Name} is on the way.", world.HealthNoteFor(v[0]), StringComparison.Ordinal);
        Assert.EndsWith(" The herbalist was still on the road.", world.FeverEpitaph(v[0]), StringComparison.Ordinal);
        v[0].TendedBy = v[1].Id;
        v[0].FeverDay = 7;
        Assert.Equal($"{v[0].Name} has a fever; {v[1].Name} has tended them, and they'll be up in four days.", world.HealthNoteFor(v[0]));
    }

    [Theory]
    [InlineData("tended")]
    [InlineData("whom")]
    public void TheTendingFieldsAreHashed(string field)
    {
        SimWorld world = Founded().World;
        Villager a = world.Villagers.First(x => x.Alive);
        ulong before = Kith.Sim.Determinism.StateHash.Compute(world);
        if (field == "tended") { a.TendedBy = 2; } else { a.TendingWhom = 2; }
        Assert.NotEqual(before, Kith.Sim.Determinism.StateHash.Compute(world));
    }

    [Fact]
    public void TheTendingFieldsAreSaved()
    {
        SimLoop loop = Founded();
        Villager a = loop.World.Villagers.First(x => x.Alive);
        a.TendedBy = 3;
        a.TendingWhom = 4;
        var document = Kith.Sim.Persistence.SaveGame.Capture(loop, "test", "now", "test");
        SimWorld back = Kith.Sim.Persistence.SaveGame.Load(System.Text.Json.Nodes.JsonNode.Parse(Kith.Sim.Persistence.SaveFile.TextOf(document))!.AsObject(), loop.World.Config).World;
        Villager b = back.Villagers.Single(x => x.Id == a.Id);
        Assert.Equal((3, 4), (b.TendedBy, b.TendingWhom));
    }

    // ---------------------------------------------------------------
    //  Step 5 — herbalism, and the old remedies (written down)
    // ---------------------------------------------------------------

    /// <summary>The herbalist grows a skill of their own, and its technique is the old remedies — written down (Joe, D954).</summary>
    [Fact]
    public void HerbalismIsASkillAndTheOldRemediesAreWrittenDown()
    {
        SimWorld world = Founded(ShippedConfig.Load()).World;
        SkillRow skill = Assert.Single(world.Config.Skills, s => s.GrownBy == JobKind.Herbalist);
        Assert.Equal("herbalism", skill.Name);
        TechniqueRow remedies = Assert.Single(world.Config.Techniques, t => t.Skill == skill.Id);
        Assert.Equal(("the old remedies", 25), (remedies.Name, remedies.TendedDaysLeftPercent));
        Assert.True(remedies.Recordable, "Joe (D954): the old remedies are written down in the library");
        Assert.True(world.BuildingsCatalog[BuildingKind.GreatLibrary]!.Shelves >= world.Config.Techniques.Count);
    }

    /// <summary>⭐ Known, the old remedies leave a tended patient a quarter of their fever's days left; untaught, half.</summary>
    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 1)]
    public void TheOldRemediesGetThemUpTwiceAsFast(bool known, int daysLeft)
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(1, Config with { FeverStartRunDownOneIn = 0, FeverStartWeakOneIn = 0, FeverStartWellOneIn = 0, FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 });
        SimWorld world = loop.World;
        int id = world.Config.Techniques.Single(t => t.Name == "the old remedies").Id;
        Villager ada = world.Villagers.First(x => x.Alive && x.Id != herbalist.Id);
        world.GiveAFever(ada);
        for (int t = 0; t < world.Config.TicksPerDay * 9 && ada.TendedBy == 0; t++)
        {
            // Known posed each tick: with nobody alive who knows it the knowledge pass would lock it again, as it should.
            if (known)
            {
                world.KnowledgeStates[id] = KnowledgeState.Known;
            }

            ada.FeverDay = 3;  // seven days left when the herbalist arrives
            loop.StepOnce();
        }

        Assert.Equal(herbalist.Id, ada.TendedBy);
        Assert.Equal(daysLeft, world.Config.FeverDays - ada.FeverDay);
    }

    // ---------------------------------------------------------------
    //  Step 6 — fever foretold at autumn's turn
    // ---------------------------------------------------------------

    /// <summary>The autumn turn's read, on a village posed at it.</summary>
    private static IReadOnlyList<string> Foretold(SimWorld world)
    {
        int before = world.Moments.Count;
        At(world, 6);
        new HealthSystem().Execute(world);
        return world.Moments.Skip(before).Where(m => m.Title == "Fever comes with the winter").Select(m => m.Body).ToList();
    }

    /// <summary>
    /// ⭐ At autumn's turn a village with weak people and no herbalist is told (Joe's call 4): who could die of it, and what would
    /// see them through.
    /// </summary>
    [Fact]
    public void AnAutumnWithTheWeakAndNoHerbalistIsForetold()
    {
        SimWorld world = Founded().World;
        world.FirstIllnessTick = 0;
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        v[0].PlainSeasons = 12;
        v[1].PlainSeasons = 12;
        v[2].LifeStage = LifeStage.Elder;
        string said = Assert.Single(Foretold(world));
        Assert.Equal("Fever comes with the winter. Here two are run down and one is old; a herbalist could save some of them.", said);
    }

    /// <summary>⭐ A village with no founders' chest waits the same (D1384): the hut unlearned, no warning names a herbalist it cannot have.</summary>
    [Fact]
    public void AVillageThatCannotBuildTheHutIsNotForetold()
    {
        SimWorld world = Founded().World;
        world.Villagers.First(x => x.Alive).PlainSeasons = 12;
        Assert.False(world.IsUnlocked(BuildingKind.HerbalistsHut));
        Assert.Empty(Foretold(world));
    }

    /// <summary>
    /// ⭐ A small, well-fed village with only an old one is not told (Joe's call 17(a), D962) — a big one is; and 0 tells every
    /// village with weak people, as D954 did. *(Since D1222, while fever cannot yet kill this winter: the grace is posed long.)*
    /// </summary>
    [Theory]
    [InlineData(50, false)]
    [InlineData(3, true)]
    [InlineData(0, true)]
    public void OnlyARunDownOrABigVillageIsForetold(int villageSize, bool told)
    {
        SimWorld world = Founded(Config with { FeverWarningVillageSize = villageSize, FeverGraceYears = 5 }).World;
        world.FirstIllnessTick = 0;
        world.Villagers.First(x => x.Alive).LifeStage = LifeStage.Elder;
        IReadOnlyList<string> said = Foretold(world);
        Assert.Equal(told, said.Count == 1);
        if (told)
        {
            Assert.Equal("Fever comes with the winter. Here one is old; a herbalist could save some of them.", said[0]);
        }
    }

    /// <summary>
    /// ⭐ A small, well-fed village is told once fever can kill before the coming winter is out (Joe, D1222, *"Yes, build both"*;
    /// the gate's finding 1, D1220 — Millbrook lost one to a fever no autumn foretold): the grace running out on the winter's last
    /// tick is told, on the spring's first is not.
    /// </summary>
    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    public void ASmallWellFedVillageIsForetoldOnceFeverCanKillThisWinter(int offset, bool told)
    {
        SimWorld world = Founded().World;
        world.Villagers.First(x => x.Alive).LifeStage = LifeStage.Elder;
        ulong season = (ulong)world.Config.TicksPerDay * (ulong)world.Config.DaysPerSeason;
        ulong grace = (ulong)world.Config.FeverGraceYears * (ulong)world.Config.TicksPerYear;
        // Autumn's turn is the sixth season's first tick (Foretold); its winter ends two seasons on.
        world.FirstIllnessTick = (ulong)((long)(8UL * season - grace) + offset);
        Assert.True(world.Population < world.Config.FeverWarningVillageSize);
        IReadOnlyList<string> said = Foretold(world);
        Assert.Equal(told, said.Count == 1);
        if (told)
        {
            Assert.Equal("Fever comes with the winter. Here one is old; a herbalist could save some of them.", said[0]);
        }
    }

    /// <summary>
    /// ⭐ Remedies enough is not reach (Joe, D1222; the gate's finding 2, D1220 — every fever death traced on his Willowdale and
    /// Ashbourne lived beyond the herbs): an old one at home within three days' walk of the hut is not foretold; moved beyond it,
    /// they are, and told why.
    /// </summary>
    [Fact]
    public void RemediesEnoughButTheWeakBeyondTheHerbsIsForetold()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        hut.Store.Receive(Goods.Remedy, 10);
        int reach = (world.Config.FeverCrisisDay - 2) * world.Config.TicksPerDay;
        Household near = world.Households.First(h => h.HomeTile is GridPos home && world.TravelCost.TicksBetween(hut.Tile, home) <= reach
            && world.Villagers.Any(x => x.Alive && x.HouseholdId == h.Id));
        world.Villagers.First(x => x.Alive && x.HouseholdId == near.Id).LifeStage = LifeStage.Elder;
        Assert.Equal(0, world.WeakBeyondTheHerbs());
        Assert.Empty(Foretold(world));

        GridPos away = Enumerable.Range(0, world.Map.Width * world.Map.Height)
            .Select(i => new GridPos(i % world.Map.Width + world.Map.MinX, i / world.Map.Width + world.Map.MinY))
            .First(t => world.TravelCost.TicksBetween(hut.Tile, t) is int ticks && ticks > reach && ticks < 40);
        near.HomePosition = Point.CentreOf(away);
        Assert.Equal(1, world.WeakBeyondTheHerbs());
        Assert.Equal(
            "Fever comes with the winter. The herbalist has remedies enough, but one of the weak here lives more than three days' walk "
                + "from the herbs; a hut nearer them could save them.",
            Assert.Single(Foretold(world)));
    }

    /// <summary>A herbalist with too few remedies for the weak is foretold too; one with enough, or a village with nobody weak, is not.</summary>
    [Fact]
    public void ShortOfRemediesIsForetoldAndEnoughIsNot()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        Villager[] v = world.Villagers.Where(x => x.Alive).ToArray();
        v[0].PlainSeasons = 12;
        v[1].PlainSeasons = 12;
        Assert.Equal("Fever comes with the winter. The herbalist has no remedies for the two here who could die of it.", Assert.Single(Foretold(world)));
        hut.Store.Receive(Goods.Remedy, 2);
        Assert.Empty(Foretold(world));

        SimWorld well = Founded().World;
        Assert.Empty(Foretold(well));
        SimWorld off = Founded(Config with { FeverDays = 0 }).World;
        off.Villagers.First(x => x.Alive).PlainSeasons = 12;
        Assert.Empty(Foretold(off));
    }

    // ---------------------------------------------------------------
    //  Step 7 — the hut's card (the sim's sentence)
    // ---------------------------------------------------------------

    /// <summary>
    /// The hut's card says who keeps it — or that nobody does — and how many homes are beyond a fever's crisis away (Joe's call
    /// 11; D843's trap: a reach counted on the card).
    /// </summary>
    [Fact]
    public void TheHutsCardSaysWhoKeepsItAndTheHomesTooFar()
    {
        SimWorld world = Founded().World;
        world.FirstIllnessTick = 0;
        Workplace hut = FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);
        Assert.Equal((false, "Nobody keeps it — the village wants a herbalist here."), world.SayTheHerbalistsHut(hut));

        SimWorld kept = Founded().World;
        Workplace near = RaiseAHut(kept);
        Villager keeper = kept.Villagers.Single(x => x.WorkplaceId == near.Id);
        int far = kept.HomesTooFarFrom(near);
        (bool working, string said) = kept.SayTheHerbalistsHut(near);
        Assert.True(working);
        Assert.StartsWith($"{keeper.Name} keeps the herbs.", said, StringComparison.Ordinal);
        Assert.Equal(far > 0, said.Contains("fever turns dangerous on its fifth day", StringComparison.Ordinal));

        // One home moved to a reachable tile more than three days' walk off: one more too far, and the card says so.
        Household other = kept.Households.First(h => h.HomeTile is GridPos home && kept.TravelCost.TicksBetween(near.Tile, home) <= 12);
        GridPos away = Enumerable.Range(0, kept.Map.Width * kept.Map.Height)
            .Select(i => new GridPos(i % kept.Map.Width + kept.Map.MinX, i / kept.Map.Width + kept.Map.MinY))
            .First(t => kept.TravelCost.TicksBetween(near.Tile, t) is > 12 and < 40);
        other.HomePosition = Point.CentreOf(away);
        Assert.Equal(far + 1, kept.HomesTooFarFrom(near));
        string spelled = far + 1 == 1 ? "One home is" : $"{(far + 1 == 2 ? "Two" : (far + 1).ToString(System.Globalization.CultureInfo.InvariantCulture))} homes are";
        Assert.Contains($"{spelled} more than three days' walk from here; fever turns dangerous on its fifth day.", kept.SayTheHerbalistsHut(near).Sentence, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  Step 8 — the golden that reaches a fever and a tending (Phase 6 gate item 2)
    // ---------------------------------------------------------------

    /// <summary>The posed village: the fixture's founding run down, fever on, a hut and its pinned herbalist, two winters on.</summary>
    private static (ulong Hash, int Fevers, int Tended, int Made, int Gathered, int Died) TheFeverGoldensVillage(bool fever)
    {
        // ⚠️ THE FEVER POSED, NOT DRAWN (D1355): at the shipped 1 in 90 a day for the run down, a winter's fever was the draw's —
        // and when the founders' houses moved off the forester's ground (D1355) two winters passed with none, and the golden's
        // premise failed. One in ten, so the premise is the pose's; fever off, the same village with none.
        SimLoop loop = Founded(fever ? Config with { FeverStartRunDownOneIn = 10 } : Config with { FeverDays = 0, FeverStartRunDownOneIn = 10 });
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        foreach (Villager v in world.Villagers.Where(x => x.Alive && x.WorkplaceId != hut.Id))
        {
            v.PlainSeasons = 12;
            v.PlainOn = FoodGroup.Forage;
        }

        int fevers = 0, tended = 0, made = 0, gathered = 0;
        var seenFever = new HashSet<(int, int)>();
        var seenTended = new HashSet<(int, int)>();
        int lastRemedies = 0, lastHerbs = 0;
        for (int t = 0; t < world.Config.TicksPerYear * 2; t++)
        {
            loop.StepOnce();
            foreach (Villager v in world.Villagers)
            {
                if (v.FeverDay > 0 && seenFever.Add((v.Id, v.FeverYear))) { fevers++; }
                if (v.TendedBy != 0 && seenTended.Add((v.Id, v.FeverYear))) { tended++; }
            }

            made += Math.Max(0, hut.Store[Goods.Remedy] - lastRemedies);
            gathered += Math.Max(0, hut.Store[Goods.Herbs] - lastHerbs);
            (lastRemedies, lastHerbs) = (hut.Store[Goods.Remedy], hut.Store[Goods.Herbs]);
        }

        return (Kith.Sim.Determinism.StateHash.Compute(world), fevers, tended, made, gathered,
            world.Villagers.Count(v => v.CauseOfDeath == CauseOfDeath.Fever));
    }

    private const ulong FeverGoldenHash = 17729457489225081684UL; // 11311689629332571102 until houses off fences and other buildings' ground (D1355), with the fever posed at 1 in 10 (with the rule off the new pose reads 278902016086601263; the old pose with every new condition off gives the old number). 17627034357423744534 until the autumn's nuts and roots (7E, D1246, `wild-split.md §5.3`): a forager's autumn trip on the deep wood or its edge brings nuts or roots, held as their own goods — proven by ablation, the forage piece alone moves it and the hunt's kinds and trapping alone move nothing; 11311718500062901976 until a building's history was hashed (D1173, `building-history.md §7`, piece 1 of Joe's Willowdale note 14): what each workplace has made and who has worked it, mixed sparsely under three new tags — ⭐ PROVEN BY ABLATION: with the three mixes out every hash this slice moved gives back exactly its value before; re-taken at D961 (a remedy fetched from home; D958, D960 before)

    /// <summary>
    /// ⭐ A GOLDEN THAT REACHES FEVER AND ITS ANSWER (Phase 6 gate item 2): herbs gathered, remedies made, a winter's fevers, the
    /// herbalist at a bedside — every other golden is a village that never builds the hut. Fever off, the same village hashes
    /// otherwise: the guard has teeth both ways.
    /// </summary>
    [Fact]
    public void TheGoldenThatSeesAFeverTended()
    {
        var on = TheFeverGoldensVillage(fever: true);
        Assert.True(on.Gathered > 0, "no herbs gathered");
        Assert.True(on.Made > 0, "no remedy made");
        Assert.True(on.Fevers > 0, "no fever");
        Assert.True(on.Tended > 0, "nobody tended");
        Assert.Equal(on, TheFeverGoldensVillage(fever: true));
        Assert.NotEqual(on.Hash, TheFeverGoldensVillage(fever: false).Hash);
        Assert.Equal(FeverGoldenHash, on.Hash);
    }

    /// <summary>
    /// ⭐ A fevered herbalist doses themselves from their own shelf (D959): tended from the first day — never dying of it, up
    /// sooner — while a remedy is there; with none, they lie untended like anyone.
    /// </summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void AFeveredHerbalistDosesThemselves(int remedies, bool dosed)
    {
        (SimLoop loop, Workplace hut, Villager herbalist) = Kept(remedies, Config with { FeverStartRunDownOneIn = 1, FeverStartWeakOneIn = 1, FeverStartWellOneIn = 1 });
        SimWorld world = loop.World;
        world.Tick += (ulong)world.Config.TicksPerDay;
        new HealthSystem().Execute(world);
        Assert.True(herbalist.FeverDay > 0, "the premise: the herbalist caught it");
        Assert.Equal(dosed ? herbalist.Id : 0, herbalist.TendedBy);
        Assert.Equal(0, hut.Store[Goods.Remedy]);
        if (dosed)
        {
            Assert.Equal(world.Config.FeverDays - ((world.Config.FeverDays - 1) / 2), herbalist.FeverDay);
        }
    }

    /// <summary>Call 7's promise kept on the card (D959): a hut with no woods in its ring says it gathers no herbs.</summary>
    [Fact]
    public void AHutWithNoWoodsNearSaysSo()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        Assert.DoesNotContain("No woods grow", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
        int radius = hut.GatheringRadius + 1;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Forest)
                {
                    world.SetTerrain(at, Terrain.Grass);
                }
            }
        }

        Assert.Contains("No woods grow within reach of the hut, so it gathers no herbs.", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
    }

    /// <summary>The woods of a hut's ring felled, all but <paramref name="leaving"/> tiles.</summary>
    internal static void FellTheRing(SimWorld world, Workplace hut, int leaving)
    {
        int radius = hut.GatheringRadius + 1;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Forest && Math.Abs(dx) + Math.Abs(dy) <= hut.GatheringRadius && leaving-- <= 0)
                {
                    world.SetTerrain(at, Terrain.Grass);
                }
            }
        }
    }

    private static Villager KeeperOf(SimWorld world, Workplace hut) => world.Villagers.Single(v => v.WorkplaceId == hut.Id);

    /// <summary>
    /// 🐞⭐ <b>A hut whose keeper is on their round is not stopped</b> (D1397, Joe: <i>"why does the herbalist hut say there is nothing to
    /// make…"</i>). A remedy is made the moment there are herbs for one, so the shelf is nearly always short of the next: through a
    /// whole year with room under both limits the hut has no reason to be stopped, while the keeper's own question — whether a
    /// remedy can be made this minute — goes on being answered as it was.
    /// </summary>
    [Fact]
    public void AHutOnItsRoundIsNotStopped()
    {
        SimLoop loop = Founded();
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        world.StockLimits.Set(Goods.Herbs, 500);
        world.StockLimits.Set(Goods.Remedy, 500);
        int shortOfHerbs = 0;
        var seasons = new HashSet<Season>();
        for (int t = 0; t < world.Config.TicksPerYear; t++)
        {
            loop.StepOnce();
            if (!hut.WorkerIds.Any())
            {
                continue;
            }

            seasons.Add(world.Clock.Season);
            shortOfHerbs += world.WhyTheBatchWaits(hut) is null ? 0 : 1;
            Assert.True(world.IdleReasonOf(hut) is null, $"{world.Clock}: {world.IdleNote(hut)}");
        }

        Assert.Equal(4, seasons.Count);
        Assert.True(shortOfHerbs > world.Config.TicksPerYear / 4, $"the premise: the shelf is often short of a remedy's herbs ({shortOfHerbs})");
        Assert.True(world.Workplaces.Single(w => w.Id == hut.Id).Store[Goods.Remedy] > 0, "the premise: remedies were made");
    }

    /// <summary>
    /// The herbs limit met with too few on the shelf for a remedy (D1397): herbs are missing and nobody will fetch them, so it says
    /// so, and that the limit is why — but not while the keeper is bringing home enough, nor while some lie on the ground to fetch.
    /// </summary>
    [Fact]
    public void AHerbsLimitTooLowForARemedyIsHerbsMissing()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        Assert.Null(world.IdleReasonOf(hut));
        world.StockLimits.Set(Goods.Herbs, 1);
        hut.Store.Receive(Goods.Herbs, 1);
        Assert.Equal((IdleKind.GoodMissing, (Goods?)Goods.Herbs), (world.IdleReasonOf(hut)!.Value.Kind, world.IdleReasonOf(hut)!.Value.Good));
        Assert.EndsWith("holds 1 herbs, and a remedy takes 2. No more are gathered: you asked the village to keep 1 herbs and it has 1.",
            world.IdleNote(hut), StringComparison.Ordinal);

        // One in the arms and one on the shelf is a remedy: on the way, not missing.
        Villager keeper = KeeperOf(world, hut);
        keeper.State = VillagerState.CarryingHerbs;
        keeper.Carried.Receive(Goods.Herbs, 1);
        Assert.True(world.LimitIsMet(Goods.Herbs), "the premise: a load on its way home counts");
        Assert.Null(world.IdleReasonOf(hut));
        Assert.True(keeper.Carried.TryTake(Goods.Herbs, 1));

        // And a heap on the ground is fetched, limit or no limit.
        Assert.NotNull(world.IdleReasonOf(hut));
        world.SetDown(world.Map.FoundingSite, Goods.Herbs, 3);
        Assert.NotNull(world.AHeapForTheHut(hut));
        Assert.Null(world.IdleReasonOf(hut));
    }

    /// <summary>Winter is not a fault (D147, D960): with an empty shelf, no woods and the herbs limit met, the keeper waits for the sick.</summary>
    [Fact]
    public void AHutInWinterIsNotStopped()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        FellTheRing(world, hut, leaving: 0);
        world.StockLimits.Set(Goods.Herbs, 0);
        Assert.Equal(IdleKind.NoGround, world.IdleReasonOf(hut)!.Value.Kind);
        At(world, 3);
        Assert.Null(world.IdleReasonOf(hut));
        KeeperOf(world, hut).State = VillagerState.WaitingAtTheHut;
        (bool working, string said) = world.SayTheHerbalistsHut(hut);
        Assert.True(working);
        Assert.Contains("is at the hut, ready for the sick.", said, StringComparison.Ordinal);

        // A met remedy limit is still "enough already", in any season, and first of all the reasons.
        world.StockLimits.Set(Goods.Remedy, 0);
        Assert.Equal(IdleKind.EnoughAlready, world.IdleReasonOf(hut)!.Value.Kind);
        At(world, 1);
        Assert.Equal(IdleKind.EnoughAlready, world.IdleReasonOf(hut)!.Value.Kind);
    }

    /// <summary>
    /// ⭐ The card says how it is going (D1397): what the keeper is at, what a trip brings back and why so little, and what a remedy takes —
    /// the number the trip really brings.
    /// </summary>
    [Fact]
    public void TheCardSaysHowTheHerbsAreComingIn()
    {
        SimLoop loop = Founded();
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        Villager keeper = KeeperOf(world, hut);
        world.StockLimits.Set(Goods.Herbs, 500);
        keeper.Vigour = 100;
        FellTheRing(world, hut, leaving: VillageEconomy.TilesInRing(hut.GatheringRadius) * 35 / 100);  // his ring in Millbrook, 35% wooded

        Assert.Equal(1, world.HerbsAGatherAt(hut));
        const string Thin = " Each trip brings back 1, because the woods here are thin. A remedy takes 2.";
        foreach ((VillagerState state, string doing) in new[]
        {
            (VillagerState.WalkingToTheHerbs, "is gathering herbs."), (VillagerState.GatheringHerbs, "is gathering herbs."),
            (VillagerState.WorkingABatch, "is making a remedy."), (VillagerState.TravelingToABatch, "is making a remedy."),
            (VillagerState.FetchingHerbsOffTheGround, "is fetching herbs off the ground."), (VillagerState.TravelingHome, "keeps the herbs."),
        })
        {
            keeper.State = state;
            Assert.StartsWith($"{keeper.Name} {doing}{Thin}", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
        }

        // Carrying: herbs are the gather's last leg; a remedy nobody needed, on its way back to the shelf, is not.
        keeper.State = VillagerState.CarryingHerbs;
        Assert.StartsWith($"{keeper.Name} keeps the herbs.", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
        keeper.Carried.Receive(Goods.Herbs, 1);
        Assert.StartsWith($"{keeper.Name} is gathering herbs.", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);

        // At the limit nobody gathers, so nothing is said of a trip; in winter, when they will again.
        world.StockLimits.Set(Goods.Herbs, 0);
        Assert.DoesNotContain("Each trip", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
        hut.Store.Receive(Goods.Herbs, 2);
        Assert.True(world.SayTheHerbalistsHut(hut).Working, "the premise: herbs for a remedy, so the hut is at work");
        Assert.DoesNotContain("Each trip", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
        world.StockLimits.Set(Goods.Herbs, 500);
        At(world, 3);
        Assert.DoesNotContain("again in spring", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal); // the last load, still coming home
        keeper.State = VillagerState.TravelingHome;
        Assert.Contains(" Herbs are gathered again in spring.", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
        Assert.DoesNotContain("Each trip", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
    }

    /// <summary>Good woods are not called thin, and the number is what this keeper carries home: an old one brings less (D1397).</summary>
    [Fact]
    public void TheCardsTripIsTheTripTheKeeperMakes()
    {
        SimLoop loop = Founded(Config with { HerbsPerGather = 40 });
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        Villager keeper = KeeperOf(world, hut);
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            if (world.Map.Tiles[i] == Terrain.Grass)
            {
                world.SetTerrain(world.Zones.PositionOf(i), Terrain.Forest);
            }
        }

        world.StockLimits.Set(Goods.Herbs, 5000);
        world.StockLimits.Set(Goods.Remedy, 5000);
        int checkedTrips = 0;
        for (int t = 0; t < world.Config.TicksPerDay * 30; t++)
        {
            string before = world.SayTheHerbalistsHut(hut).Sentence;
            int had = keeper.Carried[Goods.Herbs];
            loop.StepOnce();
            int brought = keeper.Carried[Goods.Herbs] - had;
            if (brought > 0)
            {
                checkedTrips++;
                Assert.Contains($" Each trip brings back {brought}. A remedy takes 2.", before, StringComparison.Ordinal);
            }
        }

        Assert.True(checkedTrips > 0, "no trip was made, so this proves nothing");
        keeper.Vigour = 50;
        int half = world.HerbsAGatherAt(hut) / 2;
        Assert.Contains($" Each trip brings back {half}. A", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
    }

    /// <summary>A small trip out of good woods is the other huts' doing (D260's share), and the card says that, not that the woods are thin.</summary>
    [Fact]
    public void AWoodSharedWithOtherHutsIsNotCalledThin()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            if (world.Map.Tiles[i] == Terrain.Grass)
            {
                world.SetTerrain(world.Zones.PositionOf(i), Terrain.Forest);
            }
        }

        // ⭐ His Millbrook: three trees in five of the ring's ground, and the gatherer's hut close by working them too — named.
        Assert.DoesNotContain("because", world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
        Workplace beside = Assert.Single(world.Workplaces, w => w.Id != hut.Id && w.GatheringRadius > 0);
        int ring = VillageEconomy.TilesInRing(hut.GatheringRadius);
        FellTheRing(world, hut, leaving: ring * 3 / 5);
        Assert.InRange(world.ForestTilesWithin(hut.Tile, hut.GatheringRadius), (ring + 1) / 2, ring);
        Assert.InRange(world.WoodedShareAround(hut) / SimWorld.ShareScale, 1, (ring - 1) / 2);
        Assert.Contains($" Each trip brings back 1, because {beside.Name} gathers in the same woods. A remedy takes 2.",
            world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);

        // Several: no one of them to name.
        for (int i = 0; i < 4; i++)
        {
            FoodChainTests.RaiseA(world, BuildingKind.HerbalistsHut);
        }

        Assert.Equal(1, world.HerbsAGatherAt(hut));
        Assert.Contains(" Each trip brings back 1, because other huts gather in the same woods. A remedy takes 2.",
            world.SayTheHerbalistsHut(hut).Sentence, StringComparison.Ordinal);
    }

    /// <summary>⭐ The card's light and the badge are one answer (D1397): stopped on the card exactly when there is a reason, and its words there.</summary>
    [Fact]
    public void TheHutsCardIsStoppedExactlyWhenItsBadgeIs()
    {
        SimLoop loop = Founded();
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        int stopped = 0, going = 0;
        void Agree()
        {
            (bool working, string said) = world.SayTheHerbalistsHut(hut);
            IdleReason? reason = world.IdleReasonOf(hut);
            Assert.Equal(reason is null, working);
            stopped += working ? 0 : 1;
            going += working ? 1 : 0;
            if (reason is IdleReason why)
            {
                Assert.Contains(why.Note[$"{hut.Name}: ".Length..], said, StringComparison.Ordinal);
            }

            Assert.True(said.Split("No woods grow").Length <= 2, $"said twice: {said}");
        }

        world.StockLimits.Set(Goods.Remedy, 3);
        for (int t = 0; t < world.Config.TicksPerDay * 60; t++)
        {
            loop.StepOnce();
            Agree();
        }

        FellTheRing(world, hut, leaving: 0);
        Agree();
        world.StockLimits.Set(Goods.Remedy, 500);
        Agree();
        Assert.True(stopped > 0 && going > 0, $"{stopped} stopped, {going} going: this proves nothing");
    }

    /// <summary>A ring with no woods gives no herbs (call 7: a hut with no woods near gathers nothing).</summary>
    [Fact]
    public void ABaldRingGivesNoHerbs()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        Assert.True(world.HerbsAGatherAt(hut) > 0);
        int radius = hut.GatheringRadius + 1;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var at = new GridPos(hut.Tile.X + dx, hut.Tile.Y + dy);
                if (world.Map.Contains(at) && world.Map.TerrainAt(at) == Terrain.Forest)
                {
                    world.SetTerrain(at, Terrain.Grass);
                }
            }
        }

        Assert.Equal(0, world.HerbsAGatherAt(hut));
    }

    // ---------------------------------------------------------------
    //  Joe's Willowdale note 12 (D1161) — remedies on the ground, and the bar's count
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ A remedy or herbs on the ground go to the hut on the herbalist's own errand (D1161): no store building takes either, so the
    /// tidy errand passes them by (<see cref="SimWorld.HasAShelf"/>) and Joe's ten — the founders' chest, carried out of the emptied
    /// cart in Year 6 and set down at the warehouse that refused them — lay there forty years, counted against his limit.
    /// </summary>
    [Fact]
    public void AHerbalistCarriesRemediesAndHerbsOffTheGroundToTheHut()
    {
        SimLoop loop = Founded(NoFeverStarts(Config));
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        GridPos yard = world.StoreBuildings[0].Tile;
        world.SetDown(yard, Goods.Remedy, 10);
        world.SetDown(yard, Goods.Herbs, 4);
        int before = (2 * world.HeldAgainstItsLimit(Goods.Remedy)) + world.HeldAgainstItsLimit(Goods.Herbs);
        bool fetched = false;
        for (int t = 0; t < world.Config.TicksPerDay * 30 && hut.Store[Goods.Remedy] < 10; t++)
        {
            loop.StepOnce();
            fetched |= world.Villagers.Any(x => x.State == VillagerState.FetchingHerbsOffTheGround);
        }

        Assert.True(fetched, "nobody was seen going for the heap");
        Assert.Equal(0, world.OnTheGround(Goods.Remedy));
        Assert.Equal(0, world.OnTheGround(Goods.Herbs));
        Assert.True(hut.Store[Goods.Remedy] >= 10, $"the hut holds {hut.Store[Goods.Remedy]} remedies");
        Assert.True((2 * hut.Store[Goods.Remedy]) + hut.Store[Goods.Herbs] >= before, "herbs or remedies were lost on the way");
        Assert.All(world.StoreBuildings, s => Assert.Equal(0, s.Store[Goods.Remedy]));
    }

    /// <summary>A hut with no room leaves the heap where it is: the errand is for a shelf that can take it.</summary>
    [Fact]
    public void AFullHutLeavesTheHeap()
    {
        SimLoop loop = Founded(NoFeverStarts(Config));
        SimWorld world = loop.World;
        Workplace hut = RaiseAHut(world);
        hut.Store.Receive(Goods.Herbs, hut.Store.FreeSpace);
        Assert.Equal(0, hut.Store.FreeSpace);
        world.SetDown(world.StoreBuildings[0].Tile, Goods.Remedy, 3);
        for (int t = 0; t < world.Config.TicksPerDay * 3; t++)
        {
            loop.StepOnce();
            Assert.DoesNotContain(world.Villagers, x => x.State == VillagerState.FetchingHerbsOffTheGround);
        }
    }

    /// <summary>
    /// ⭐ The bar's number for a good kept at the hut is every one the village holds — the shelves, the ground, the hands — the limit's
    /// own count (D1161): it read the stores alone, which never hold one, so Joe's *more* list said remedy 0 while the hut's sentence
    /// said 10 stored. A good the stores keep reads the stores, as before.
    /// </summary>
    [Fact]
    public void TheBarCountsAHutsGoodsWhereTheyAreKept()
    {
        SimWorld world = Founded().World;
        Workplace hut = RaiseAHut(world);
        hut.Store.Receive(Goods.Remedy, 5);
        world.SetDown(world.StoreBuildings[0].Tile, Goods.Remedy, 3);
        Assert.Equal(0, world.InStores(Goods.Remedy));
        Assert.Equal(8, world.HeldAgainstItsLimit(Goods.Remedy));
        Assert.Equal(8, world.HeldForTheBar(Goods.Remedy));

        world.SetDown(world.StoreBuildings[0].Tile, Goods.Logs, 7);
        Assert.Equal(world.InStores(Goods.Logs), world.HeldForTheBar(Goods.Logs));
    }
}

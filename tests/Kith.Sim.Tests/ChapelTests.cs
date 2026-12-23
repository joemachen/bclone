using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.Systems;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// 7B (`specs/faith-chapel.md`; Joe's call 1, D1033; D1231–): the chapel and its priest; a service, offered where a rest at home
/// begins, for adults within its reach; and the comfort it is — easing grief, and only grief. Learned at the cemetery's fifth
/// burial; the church its second rung, by the village's size.
/// </summary>
public sealed class ChapelTests
{
    private readonly ITestOutputHelper _output;

    public ChapelTests(ITestOutputHelper output) => _output = output;

    private static SimConfig Config => VillageFixtures.Village;

    private static ulong SeasonTicks(SimConfig c) => (ulong)c.TicksPerDay * (ulong)c.DaysPerSeason;

    // -----------------------------------------------------------------
    //  The service (§5.4)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐ An open chapel: adults within reach go to a service, sit it, and come home — never inside <c>chapel_every_days</c>, never
    /// a child, never the priest to their own. Red with the service out of the rest chain (both of its places).
    /// </summary>
    [Fact]
    public void AdultsWithinReachGoToAServiceAndComeHome()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        Workplace chapel = AChapel(world);
        Villager priest = Lead(world, chapel);

        var lastDay = new Dictionary<int, int>();
        int services = 0;
        bool aChildWent = false, tooSoon = false, thePriestSat = false, sat = false, cameHome = false, ledADay = false;
        for (int tick = 0; tick < config.TicksPerSeason - 2; tick++)
        {
            loop.StepOnce();
            ledADay |= priest.State == VillagerState.LeadingTheServices && priest.Tile == chapel.Tile;
            foreach (Villager v in world.Villagers)
            {
                aChildWent |= !v.CanWork && v.State is VillagerState.WalkingToTheService or VillagerState.AtTheService;
                thePriestSat |= v.Id == priest.Id && v.State == VillagerState.AtTheService;
                sat |= v.State == VillagerState.AtTheService && v.Tile == chapel.Tile;
                if (v.LastServiceDay > 0 && lastDay.GetValueOrDefault(v.Id) != v.LastServiceDay)
                {
                    if (lastDay.TryGetValue(v.Id, out int before) && v.LastServiceDay - before < config.ChapelEveryDays)
                    {
                        tooSoon = true;
                    }

                    lastDay[v.Id] = v.LastServiceDay;
                    services++;
                }

                cameHome |= v.LastServiceDay > 0 && v.State != VillagerState.AtTheService && v.Tile == world.HomePlaceOf(v);
            }
        }

        _output.WriteLine($"services {services} by {lastDay.Count} people; chapel's count {chapel.EveningsThisSeason}; {world.SayTheChapel(chapel).Sentence}");
        Assert.True(services > 0, "Nobody went to a service at an open chapel among the homes.");
        Assert.True(sat, "Nobody was seen sitting through a service in the chapel.");
        Assert.True(cameHome, "Nobody who went came home.");
        Assert.True(ledADay, "The priest never spent a day at the chapel.");
        Assert.False(aChildWent, "A child went to a service.");
        Assert.False(tooSoon, "Somebody went again inside chapel_every_days.");
        Assert.False(thePriestSat, "The priest sat through their own service.");
        Assert.Equal(services, chapel.EveningsThisSeason);
    }

    /// <summary>
    /// ⭐ A child goes to a service behind a parent (`family.md §5.2`, Joe's pick 7A, D1373) — only behind them, and is counted; a child
    /// with no parent here never goes.
    /// </summary>
    [Fact]
    public void AChildGoesToAServiceBehindAParent()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        Workplace chapel = AChapel(world);
        Villager priest = Lead(world, chapel);
        // A child to every household but the priest's, so somebody's parent goes this season.
        List<Villager> children = world.Households.Where(h => h.Id != priest.HouseholdId)
            .Select(h => ChildhoodTests.AChildOf(world, world.Villagers.First(v => v.CanWork && v.HouseholdId == h.Id))).ToList();
        Villager alone = LibraryBorrowingTests.AChildIn(world, world.HouseholdOf(children[0]));

        int setOut = ChildhoodTests.SetOutOnlyBehindAParent(loop, children, VillagerState.WalkingToTheService, VillagerState.AtTheService,
            () => world.Tick < (ulong)(4 * Config.TicksPerSeason));
        _output.WriteLine($"children set out {setOut} times; sat {children.Count(c => c.LastServiceDay > 0)} of {children.Count}");
        Assert.True(setOut > 0, "No child went to a service behind a parent.");
        Assert.True(children.Any(c => c.LastServiceDay > 0), "A child set out and none sat through a service.");
        Assert.Equal(0, alone.LastServiceDay);
    }

    /// <summary>⛔ A home beyond the chapel's reach never goes: the reach shrunk to nothing, the chapel open, and nobody walks.</summary>
    [Fact]
    public void AHomeBeyondReachDoesNotGo()
    {
        SimConfig config = Config with { ChapelReachTiles = 1 };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        Workplace chapel = AChapel(world);
        Villager priest = Lead(world, chapel);

        // The priest's own walk to their chapel is the congregation's walk (`LeadTheServices`); everyone else's must not happen.
        bool went = false;
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            went |= world.Villagers.Any(v => v.Id != priest.Id && v.State is VillagerState.WalkingToTheService or VillagerState.AtTheService);
        }

        Assert.False(went, "Somebody went to a service from beyond the chapel's reach.");
        Assert.Contains("nobody comes", world.SayTheChapel(chapel).Sentence, StringComparison.Ordinal);
    }

    /// <summary>⛔ No priest, no service: the chapel says why, and nobody goes (Joe's call 1: a priest leads them).</summary>
    [Fact]
    public void WithoutAPriestThereIsNoService()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        Workplace chapel = AChapel(world);
        world.SetJobLimit(JobKind.Priest, 0);

        bool went = false;
        for (int tick = 0; tick < config.TicksPerSeason; tick++)
        {
            loop.StepOnce();
            went |= world.Villagers.Any(v => v.State is VillagerState.WalkingToTheService or VillagerState.AtTheService);
        }

        Assert.Empty(chapel.WorkerIds);
        Assert.False(went, "Somebody went to a service at a chapel with no priest.");
        Assert.Contains("No priest", world.WhyTheChapelIsShut(chapel), StringComparison.Ordinal);
        Assert.False(world.SayTheChapel(chapel).Working);
    }

    /// <summary>A priest is wanted for each seat of a standing chapel — none for a site — and stands down while food comes first.</summary>
    [Fact]
    public void APriestIsWantedForAStandingChapelAndNoneForASite()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        world.GraveGeneration = world.SmallCemeteryHolds;
        Assert.Equal(0, LabourQuota.PriestsWanted(world));

        Workplace site = MarkAChapel(world);
        Assert.True(site.IsSite);
        Assert.Equal(0, LabourQuota.PriestsWanted(world));

        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        GridPos stood = site.Tile;
        world.Complete(site);
        Workplace chapel = world.Workplaces.Single(w => !w.IsSite && w.Tile == stood && w.Kind == JobKind.Priest);
        Assert.Equal(chapel.Places, LabourQuota.PriestsWanted(world));
        Assert.Equal(1, chapel.Places);
    }

    /// <summary>
    /// ⭐ Hired by the village from the shipped rows — nobody seated by hand, no number typed — and at the chapel. Red with the
    /// priest out of <c>KindsInOrder</c>.
    /// </summary>
    [Fact]
    public void TheVillageHiresAPriest()
    {
        SimConfig config = Config;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        ToolsTests.KeepTheVillageWarmAndFed(world);
        Workplace chapel = AChapel(world);
        for (int tick = 0; tick < config.TicksPerSeason && chapel.WorkerIds.Count == 0; tick++)
        {
            loop.StepOnce();
        }

        _output.WriteLine($"{world.WhoLeadsTheServices(chapel) ?? "nobody"}; {world.WhyTheChapelIsShut(chapel) ?? "open"}");
        Assert.NotEmpty(chapel.WorkerIds);
        Assert.Null(world.WhyTheChapelIsShut(chapel));
        Assert.EndsWith("leads the services.", world.WhoLeadsTheServices(chapel), StringComparison.Ordinal);
    }

    // -----------------------------------------------------------------
    //  The comfort (§5.1): grief, and only grief
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐ Grieving and a second cause, and a service: grief eased, content — and the card names who they grieve and the services.
    /// Red with the service's comfort read as never held.
    /// </summary>
    [Fact]
    public void AServiceEasesGrief()
    {
        SimWorld world = WorldAtTheTurnOf(1);
        (Villager adult, Household home, Villager lost) = AGrievingAdult(world);
        home.HomePosition = null;
        adult.ServicesThisSeason = 1;
        Read(world);

        Assert.False(adult.IsUnsettled);
        Assert.NotEqual(0, adult.ContentmentComforts & (1 << (int)ContentmentComfort.ChapelService));
        Assert.Equal(
            $"{adult.Name} is content — they have no roof of their own and they are grieving {lost.Name}, but the services at the "
            + "chapel make up for it.",
            world.ContentmentNoteFor(adult));
        Assert.Equal(0, adult.ServicesThisSeason);
    }

    /// <summary>
    /// ⭐ ANY ONE WORRY (Joe, D1232: <i>"the chapel should do more than ease grief. it should also ease being unsettled"</i>): two
    /// causes, neither grief, and a service — one eased, content, and the card names the services. Red with the comfort never held.
    /// </summary>
    [Fact]
    public void AServiceEasesAnyOneWorry()
    {
        SimWorld world = WorldAtTheTurnOf(1);
        (Villager adult, Household home) = AHousedAdult(world);
        adult.CommuteTiles = 30;
        home.HomePosition = null;
        adult.ServicesThisSeason = 1;
        Read(world);

        Assert.False(adult.IsUnsettled);
        Assert.NotEqual(0, adult.ContentmentComforts & (1 << (int)ContentmentComfort.ChapelService));
        Assert.Contains("but the services at the chapel make up for it", world.ContentmentNoteFor(adult), StringComparison.Ordinal);
    }

    /// <summary>Three worries and a service: one eased, two held — still unsettled. A comfort takes off one cause, never a bar's worth.</summary>
    [Fact]
    public void AServiceEasesOneWorryNotTwo()
    {
        SimWorld world = WorldAtTheTurnOf(1);
        (Villager adult, Household home, _) = AGrievingAdult(world);
        adult.CommuteTiles = 30;
        home.HomePosition = null;
        adult.ServicesThisSeason = 3;
        Read(world);

        Assert.True(adult.IsUnsettled);
    }

    /// <summary>
    /// ⛔ Grief, the tavern and a service: each takes off what it may — the service grief, the tavern another — and never below
    /// nought; three causes, two comforts, settled.
    /// </summary>
    [Fact]
    public void GriefTheTavernAndAServiceTogether()
    {
        SimWorld world = WorldAtTheTurnOf(1);
        (Villager adult, Household home, _) = AGrievingAdult(world);
        adult.CommuteTiles = 30;
        home.HomePosition = null;
        adult.ServicesThisSeason = 1;
        adult.TavernEveningsThisSeason = 1;
        Read(world);

        Assert.False(adult.IsUnsettled);
        Assert.NotEqual(0, adult.ContentmentComforts & (1 << (int)ContentmentComfort.ChapelService));
        Assert.NotEqual(0, adult.ContentmentComforts & (1 << (int)ContentmentComfort.TavernEvening));
        Assert.Contains("the evenings at the tavern and the services at the chapel", world.ContentmentNoteFor(adult), StringComparison.Ordinal);
    }

    /// <summary>⛔ Grief alone and a service: nothing to unsettle in the first place — eased to nought, and never below it.</summary>
    [Fact]
    public void GriefAloneIsEasedToNoughtNeverBelow()
    {
        SimWorld world = WorldAtTheTurnOf(1);
        (Villager adult, _, _) = AGrievingAdult(world);
        adult.ServicesThisSeason = 3;
        Read(world);

        Assert.False(adult.IsUnsettled);
        Assert.Equal(0, adult.SeasonsUnsettled);
        Assert.NotEqual(0, adult.ContentmentComforts & (1 << (int)ContentmentComfort.ChapelService));
    }

    /// <summary>The shipped service is the tavern's shape (D1232): one service a season eases one cause.</summary>
    [Fact]
    public void TheShippedServiceIsTheTavernsShape()
    {
        SimConfig shipped = ShippedConfig.Load();
        ContentmentComfortRow service = shipped.ContentmentComforts.Single(c => c.Comfort == ContentmentComfort.ChapelService);
        ContentmentComfortRow tavern = shipped.ContentmentComforts.Single(c => c.Comfort == ContentmentComfort.TavernEvening);
        Assert.Equal((1, 1), (service.At, service.Eases));
        Assert.Equal(tavern.Eases, service.Eases);
    }

    // -----------------------------------------------------------------
    //  Learned (§5.5)
    // -----------------------------------------------------------------

    /// <summary>
    /// ⭐ THE SMALL CEMETERY FULL TEACHES THE LARGE ONE AND THE CHAPEL (Joe, D1232): both refused one burial short of the small's
    /// graves, each with its sentence, and the chapel's Lore node — which names the large — counting <i>n of 20</i>; both allowed at it. The church refused until
    /// <c>church_unlock_burials</c>, then allowed. The number is the small's own <c>graves</c>, read off its row.
    /// </summary>
    [Fact]
    public void TheLargeCemeteryAndTheChapelAreLearnedWhenASmallIsFull()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        int of = world.BuildingsCatalog[BuildingKind.CemeterySmall]!.Graves;
        Assert.Equal(20, of);
        Assert.Equal(of, world.SmallCemeteryHolds);
        world.GraveGeneration = of - 1;
        Assert.Contains($"buried {of - 1} of the {of}", world.WhyNotYet(BuildingKind.Chapel), StringComparison.Ordinal);
        Assert.Contains($"buried {of - 1} of the {of}", world.WhyNotYet(BuildingKind.CemeteryLarge), StringComparison.Ordinal);
        TechNodeRow chapelNode = world.Config.TechNodeRows.Single(n => n.Id == "chapel");
        Assert.Contains("a large one", chapelNode.Says, StringComparison.Ordinal); // the large's node is the chapel's (Lore's room)
        Assert.Equal((TechState.InSight, of - 1, of), Progress(world, chapelNode));

        world.GraveGeneration = of;
        Assert.Null(world.WhyNotYet(BuildingKind.Chapel));
        Assert.Null(world.WhyNotYet(BuildingKind.CemeteryLarge));
        Assert.Equal(TechState.Known, TechTree.StateOf(world, chapelNode).State);

        int church = world.Config.ChurchUnlockBurials;
        Assert.Equal(30, church); // D1298, Joe (F13): "church only, at 30" — 40 until then; the chapel's count, above, unchanged
        Assert.Contains($"buried half as many again — it has buried {of} of the {church}", world.WhyNotYet(BuildingKind.Church), StringComparison.Ordinal);
        world.GraveGeneration = church;
        // 7H (D1255, `materials.md` call 6): learned, a fresh church still waits in the bar on what it is built of — a chapel's
        // rebuild does not (it is priced for what the village makes).
        Assert.Contains("built of planks, and nobody here makes it yet", world.WhyNotYet(BuildingKind.Church), StringComparison.Ordinal);
        (world.SawpitLearned, world.MasonsYardLearned) = (true, true);
        Assert.Null(world.WhyNotYet(BuildingKind.Church));
    }

    /// <summary>
    /// ⭐ TWO SIZES (Joe, D1232: <i>"lets just do small and large"</i>): the medium is retired — refused by the gate and by
    /// <c>Mark</c>, even with the dead to bury — but one standing in an older save still takes its dead.
    /// </summary>
    [Fact]
    public void TheMediumIsRetiredButOneStandingStillTakesItsDead()
    {
        SimConfig shipped = ShippedConfig.Load();
        Assert.True(shipped.BuildingRows.Single(r => r.Id == (int)BuildingKind.CemeteryMedium).Retired);
        Assert.False(shipped.BuildingRows.Single(r => r.Id == (int)BuildingKind.CemeterySmall).Retired);
        Assert.False(shipped.BuildingRows.Single(r => r.Id == (int)BuildingKind.CemeteryLarge).Retired);

        SimConfig before = Config with
        {
            Buildings = Config.BuildingRows.Select(r => r.Id == (int)BuildingKind.CemeteryMedium ? r with { Retired = false } : r).ToArray(),
        };
        SimLoop loop = SimFactory.CreatePhase0(before, new InMemoryLogSink());
        SomebodyDies(loop);
        Workplace medium = FoodChainTests.RaiseA(loop.World, BuildingKind.CemeteryMedium);

        SimWorld loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject(), Config).World;
        Assert.True(loaded.BuildingsCatalog[BuildingKind.CemeteryMedium]!.Retired);
        Assert.Contains("any more", loaded.WhyNotYet(BuildingKind.CemeteryMedium), StringComparison.Ordinal);
        Assert.False(loaded.Mark(BuildingKind.CemeteryMedium, loaded.Map.FoundingSite).Allowed);
        Workplace standing = loaded.Workplaces.Single(w => w.Id == medium.Id);
        Assert.Equal(42, loaded.FreeGraves(standing));
        Assert.True(loaded.IsUnlocked(BuildingKind.CemeterySmall));
    }

    /// <summary>
    /// The moment, at the burial that fills the small cemetery — the real burial path, the dead laid by their groundskeeper, a
    /// small of one grave so one death fills it — naming the cemetery it filled (D1232's first wording).
    /// </summary>
    [Fact]
    public void TheMomentIsSaidAtTheBurialThatFillsTheSmallCemetery()
    {
        SimWorld world = BuryOneInASmallOf(graves: 1, buriedBefore: 0);
        Assert.Equal(1, world.GraveGeneration);
        Assert.True(world.ChapelLearned);
        Moment said = Assert.Single(world.Moments, m => m.Title == "A large cemetery, and a chapel");
        Assert.StartsWith("Small cemetery 1 is full", said.Body, StringComparison.Ordinal);
        Assert.Contains("a large cemetery and a chapel can be built", said.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// The village's count reaches a small's graves at a burial that filled no small (a second cemetery came first — Willowdale's):
    /// the moment all the same, in its second wording (D1232).
    /// </summary>
    [Fact]
    public void TheMomentIsSaidAtTheCountWhenNoSmallIsFull()
    {
        SimWorld world = BuryOneInASmallOf(graves: 2, buriedBefore: 1);
        Assert.Equal(2, world.GraveGeneration);
        Moment said = Assert.Single(world.Moments, m => m.Title == "A large cemetery, and a chapel");
        Assert.StartsWith("The village has buried 2 of its own — as many as a small cemetery holds", said.Body, StringComparison.Ordinal);
    }

    /// <summary>
    /// The church's moment, at the burial that reaches <c>church_unlock_burials</c> — the real path, a small of one grave so the
    /// chapel's number is already past — and the chapel's not said again (D1232).
    /// </summary>
    [Fact]
    public void TheChurchsMomentIsSaidAtItsBurial()
    {
        SimWorld world = BuryOneInASmallOf(graves: 2, buriedBefore: 2, churchAt: 3);
        Assert.Equal(3, world.GraveGeneration);
        Assert.True(world.ChurchLearned);
        Moment said = Assert.Single(world.Moments, m => m.Title == "The village could build a church");
        Assert.StartsWith("The village has buried 3 of its own. A church can be built", said.Body, StringComparison.Ordinal);
        Assert.DoesNotContain(world.Moments, m => m.Title == "A large cemetery, and a chapel");
    }

    /// <summary>
    /// ⭐ The shipped church, at thirty (D1298, Joe on the economy review's F13: <i>"church only, at 30"</i>): the thirtieth burial says
    /// it in words, and the twenty-ninth does not — the chapel's twenty is the small cemetery's and does not move.
    /// </summary>
    [Fact]
    public void TheShippedChurchComesAtTheThirtiethBurial()
    {
        // The file and the built-in default both: this fixture starts from the default, so the file needs its own line (red 1, D1298).
        Assert.Equal(30, ShippedConfig.Load().ChurchUnlockBurials);
        Assert.Equal(30, new SimConfig().ChurchUnlockBurials);
        int at = Config.ChurchUnlockBurials;
        SimWorld before = BuryOneInASmallOf(graves: 2, buriedBefore: at - 2, churchAt: at);
        Assert.False(before.ChurchLearned);
        Assert.DoesNotContain(before.Moments, m => m.Title == "The village could build a church");
        Assert.Equal(20, SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World.SmallCemeteryHolds); // the fixture's small is two

        SimWorld world = BuryOneInASmallOf(graves: 2, buriedBefore: at - 1, churchAt: at);
        Assert.True(world.ChurchLearned);
        Moment said = Assert.Single(world.Moments, m => m.Title == "The village could build a church");
        Assert.StartsWith("The village has buried thirty of its own. A church can be built", said.Body, StringComparison.Ordinal);
    }

    /// <summary>A small cemetery of <paramref name="graves"/> standing, <paramref name="buriedBefore"/> posed as buried already, and one
    /// more laid in it by its groundskeeper — the real path.</summary>
    private static SimWorld BuryOneInASmallOf(int graves, int buriedBefore, int churchAt = 40)
    {
        SimConfig config = Config with
        {
            Buildings = Config.BuildingRows.Select(r => r.Id == (int)BuildingKind.CemeterySmall
                ? r with { Graves = graves, ExtentWidth = graves, ExtentHeight = 1 }
                : r).ToArray(),
            ChurchUnlockBurials = churchAt,
        };
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Assert.False(world.ChapelLearned);
        Workplace cemetery = AStandingCemetery(loop);
        Villager keeper = world.Villagers.First(v => v.Alive && v.CanTakeAJob);
        world.VillageSharesOutWork = false;
        foreach (Workplace other in world.Workplaces)
        {
            other.WorkerIds.Remove(keeper.Id);
        }

        cemetery.WorkerIds.Add(keeper.Id);
        keeper.WorkplaceId = cemetery.Id;
        keeper.PinnedTrade = JobKind.Groundskeeper;
        world.GraveGeneration = buriedBefore;
        for (int t = 0; t < 2 * config.TicksPerYear && world.GraveGeneration == buriedBefore; t++)
        {
            loop.StepOnce();
        }

        return world;
    }

    // -----------------------------------------------------------------
    //  Saves and the hash (§7)
    // -----------------------------------------------------------------

    /// <summary>Both new villager fields are hashed, sparsely, and survive a save; a save without them reads nought.</summary>
    [Theory]
    [InlineData("last_service_day")]
    [InlineData("services_this_season")]
    public void EveryServiceFieldIsHashedAndSaved(string field)
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Villager adult = world.Villagers.First(v => v.CanWork);
        ulong before = StateHash.Compute(world);
        switch (field)
        {
            case "last_service_day": adult.LastServiceDay = 7; break;
            default: adult.ServicesThisSeason = 2; break;
        }

        Assert.NotEqual(before, StateHash.Compute(world));

        JsonObject document = SaveGame.Capture(loop, "test", "now", "test");
        SimWorld loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), world.Config).World;
        Villager back = loaded.Villagers.Single(v => v.Id == adult.Id);
        Assert.Equal(adult.LastServiceDay, back.LastServiceDay);
        Assert.Equal(adult.ServicesThisSeason, back.ServicesThisSeason);
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded));

        string text = SaveFile.TextOf(document);
        Assert.Contains($"\"{field}\"", text, StringComparison.Ordinal);
    }

    /// <summary>⛔ A save from before 7B — neither key on any villager — loads, and reads nought for both.</summary>
    [Fact]
    public void ASaveWithoutTheKeysReadsNought()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Villager adult = world.Villagers.First(v => v.CanWork);
        adult.LastServiceDay = 7;
        adult.ServicesThisSeason = 2;
        JsonObject document = JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject();
        int stripped = Strip(document, "last_service_day") + Strip(document, "services_this_season");
        Assert.Equal(2 * world.Villagers.Count, stripped);

        Villager back = SaveGame.Load(document, world.Config).World.Villagers.Single(v => v.Id == adult.Id);
        Assert.Equal(0, back.LastServiceDay);
        Assert.Equal(0, back.ServicesThisSeason);
    }

    /// <summary>Removes every <paramref name="key"/> anywhere in the document; how many it removed.</summary>
    private static int Strip(JsonNode? node, string key)
    {
        int removed = 0;
        if (node is JsonObject o)
        {
            if (o.Remove(key))
            {
                removed++;
            }

            foreach (KeyValuePair<string, JsonNode?> child in o.ToList())
            {
                removed += Strip(child.Value, key);
            }
        }
        else if (node is JsonArray a)
        {
            foreach (JsonNode? child in a)
            {
                removed += Strip(child, key);
            }
        }

        return removed;
    }

    // -----------------------------------------------------------------
    //  The church (§5.6, part 2)
    // -----------------------------------------------------------------

    /// <summary>A church placed fresh stands as a church — the priest's trade, the church's row — and reaches church_reach_tiles.</summary>
    [Fact]
    public void AChurchPlacedFreshServesFurther()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        world.GraveGeneration = world.Config.ChurchUnlockBurials;
        Assert.True(world.ChurchLearned);
        (world.SawpitLearned, world.MasonsYardLearned) = (true, true); // its planks, cut stone and slate made (7H, D1255)
        Workplace church = FoodChainTests.RaiseA(world, BuildingKind.Church);

        Assert.Equal(JobKind.Priest, church.Kind);
        Assert.True(SimWorld.IsAChurch(church));
        Assert.Equal(BuildingKind.Church, world.BuildingKindOf(church));
        Assert.Equal(world.Config.ChurchReachTiles, world.ReachOfTheChapel(church));
        Assert.Contains("church", world.WhyTheChapelIsShut(church), StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ A chapel rebuilt as a church where it stands (Joe: <i>"later the chapel can be rebuilt as a church that reaches
    /// further"</i>): the chapel holds its services while the site stands on it, and at the finish it is the same workplace — its
    /// priest and its name kept — standing as a church, with a church's reach and wear. Red with the finish raising nothing.
    /// </summary>
    [Fact]
    public void AChapelRebuiltAsAChurchKeepsItsPriestAndName()
    {
        SimWorld world = SimFactory.CreatePhase0(Config with { ChurchUnlockBurials = 1 }, new InMemoryLogSink()).World;
        Workplace chapel = AChapel(world);
        Villager priest = Lead(world, chapel);
        string name = chapel.Name;
        int id = chapel.Id;

        Assert.Null(world.WhyNoChurchRebuild(chapel));
        Assert.True(world.RebuildAsAChurch(chapel));
        Workplace site = world.ChurchRebuildOn(chapel.Tile)!;
        Assert.NotNull(site);
        Assert.Equal(BuildingKind.Church, site.Construction!.Kind);
        Assert.True(SimWorld.StandsOnABuilding(site));
        Assert.Contains("already", world.WhyNoChurchRebuild(chapel), StringComparison.Ordinal);
        Assert.False(world.RebuildAsAChurch(chapel));

        // Meanwhile it is still the chapel, open, with the chapel's reach — and the tile asks after the chapel, not the site.
        Assert.False(SimWorld.IsAChurch(chapel));
        Assert.Null(world.WhyTheChapelIsShut(chapel));
        Assert.Same(chapel, world.WorkplaceCovering(chapel.Tile));

        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        Assert.DoesNotContain(site, world.Workplaces);
        Workplace church = world.Workplaces.Single(w => w.Id == id);
        Assert.True(SimWorld.IsAChurch(church));
        Assert.Equal(name, church.Name);
        Assert.Contains(priest.Id, church.WorkerIds);
        Assert.Equal(world.Config.ChurchReachTiles, world.ReachOfTheChapel(church));
        Assert.Equal(world.Tick, church.RaisedAtTick);
        Assert.Single(world.Workplaces, w => w.Kind == JobKind.Priest);
        Assert.Equal("It is a church already.", world.WhyNoChurchRebuild(church));
    }

    /// <summary>⛔ No rebuild before the church is known: its sentence, and nothing raised.</summary>
    [Fact]
    public void NoRebuildBeforeTheChurchIsKnown()
    {
        SimWorld world = SimFactory.CreatePhase0(Config, new InMemoryLogSink()).World;
        Workplace chapel = AChapel(world);
        int before = world.Workplaces.Count;
        Assert.Contains($"of the {world.Config.ChurchUnlockBurials} it takes", world.WhyNoChurchRebuild(chapel), StringComparison.Ordinal);
        Assert.False(world.RebuildAsAChurch(chapel));
        Assert.Equal(before, world.Workplaces.Count);
    }

    /// <summary>The rebuild survives a save — the site still rebuilding the chapel, the hash the same — and a church survives one too.</summary>
    [Fact]
    public void TheRebuildAndTheChurchSurviveASave()
    {
        SimLoop loop = SimFactory.CreatePhase0(Config with { ChurchUnlockBurials = 1 }, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace chapel = AChapel(world);
        ulong unmarked = StateHash.Compute(world);
        Assert.True(world.RebuildAsAChurch(chapel));
        Assert.NotEqual(unmarked, StateHash.Compute(world));

        SimWorld loaded = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject(), world.Config).World;
        Assert.NotNull(loaded.ChurchRebuildOn(chapel.Tile));
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(loaded));

        Workplace site = world.ChurchRebuildOn(chapel.Tile)!;
        BuildFixtures.StockTheSite(site);
        for (int i = 0; i <= site.Construction!.Recipe.WorkTicks; i++)
        {
            site.Construction.Work();
        }

        world.Complete(site);
        SimWorld after = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(SaveGame.Capture(loop, "test", "now", "test")))!.AsObject(), world.Config).World;
        Assert.True(SimWorld.IsAChurch(after.Workplaces.Single(w => w.Id == chapel.Id)));
        Assert.Equal(StateHash.Compute(world), StateHash.Compute(after));
    }

    /// <summary>A chapel pulled down while it is being rebuilt calls the rebuild off.</summary>
    [Fact]
    public void PullingTheChapelDownCallsTheRebuildOff()
    {
        SimWorld world = SimFactory.CreatePhase0(Config with { ChurchUnlockBurials = 1 }, new InMemoryLogSink()).World;
        Workplace chapel = AChapel(world);
        Assert.True(world.RebuildAsAChurch(chapel));
        world.Demolish(chapel);
        Assert.Null(world.ChurchRebuildOn(chapel.Tile));
    }

    // -----------------------------------------------------------------
    //  Fixtures
    // -----------------------------------------------------------------

    /// <summary>A chapel standing near the founding — the village posed as having buried enough of its own to know it.</summary>
    internal static Workplace AChapel(SimWorld world)
    {
        world.GraveGeneration = Math.Max(world.GraveGeneration, world.SmallCemeteryHolds);
        return FoodChainTests.RaiseA(world, BuildingKind.Chapel);
    }

    private static Workplace MarkAChapel(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 3; radius < 30; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var tile = new GridPos(site.X + dx, site.Y + dy);
                    if (world.CanBuildAt(BuildingKind.Chapel, tile).Allowed && world.Mark(BuildingKind.Chapel, tile).Allowed)
                    {
                        return world.Workplaces.Last(w => w.Construction?.Kind == BuildingKind.Chapel);
                    }
                }
            }
        }

        throw new InvalidOperationException("nowhere near the founding takes a chapel");
    }

    /// <summary>A small cemetery standing near the founding, somebody having died so it may be marked; then one more dies.</summary>
    private static Workplace AStandingCemetery(SimLoop loop)
    {
        SomebodyDies(loop);
        return FoodChainTests.RaiseA(loop.World, BuildingKind.CemeterySmall);
    }

    /// <summary>The eldest working adult reaches their lifespan and the loop steps until they die — the cemeteries' gate opened.</summary>
    private static void SomebodyDies(SimLoop loop)
    {
        SimWorld world = loop.World;
        Villager eldest = world.Villagers.Where(v => v.Alive && v.CanWork).MaxBy(v => v.AgeYears)!;
        eldest.AgeYears = eldest.LifespanYears;
        for (int t = 0; t < loop.World.Config.TicksPerYear && world.DeathsEver == 0; t++)
        {
            loop.StepOnce();
        }

        Assert.True(world.DeathsEver > 0);
    }

    /// <summary>Seat a priest by hand, the share-out switched off so the pass does not unseat them.</summary>
    private static Villager Lead(SimWorld world, Workplace chapel)
    {
        world.VillageSharesOutWork = false;
        Villager hand = world.Villagers.First(v => v.Alive && v.CanTakeAJob);
        foreach (Workplace other in world.Workplaces)
        {
            other.WorkerIds.Remove(hand.Id);
        }

        chapel.WorkerIds.Add(hand.Id);
        hand.WorkplaceId = chapel.Id;
        hand.PinnedTrade = JobKind.Priest;
        return hand;
    }

    private static (TechState State, int Progress, int Of) Progress(SimWorld world, TechNodeRow node) => TechTree.StateOf(world, node);

    private static SimWorld WorldAtTheTurnOf(int season)
    {
        SimWorld world = SimWorld.Create(Config);
        world.Tick = SeasonTicks(world.Config) * (ulong)season;
        return world;
    }

    private static (Villager Adult, Household Home) AHousedAdult(SimWorld world)
    {
        Villager adult = world.Villagers.First(v => v.CanWork);
        Household home = world.FindHousehold(adult.HouseholdId)!;
        home.HomePosition ??= adult.Position;
        foreach (Villager v in world.Villagers)
        {
            if (v.HouseholdId != home.Id && world.FindHousehold(v.HouseholdId) is Household other)
            {
                other.HomePosition ??= v.Position;
            }
        }

        return (adult, home);
    }

    /// <summary>A housed adult, another of their household dead a day before the read — grieving, and nothing else held.</summary>
    private static (Villager Adult, Household Home, Villager Lost) AGrievingAdult(SimWorld world)
    {
        (Villager adult, Household home) = AHousedAdult(world);
        Villager lost = world.Villagers.First(v => v.HouseholdId == adult.HouseholdId && v.Id != adult.Id);
        lost.Alive = false;
        lost.DiedAtTick = world.Tick - 1UL;
        return (adult, home, lost);
    }

    private static void Read(SimWorld world) => new ContentmentSystem().Execute(world);
}

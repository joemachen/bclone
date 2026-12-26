using System.Collections;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

/// <summary>
/// ⭐⭐ Save and load — <b>a loaded village is the village that never stopped</b> (`specs/save-load.md §9`).
/// </summary>
/// <remarks>
/// <para>
/// ⛔ <b>THE HASH IS NOT THE SAVE</b> (D507). <c>save → load → hash == live</c> is §4's guard and it is
/// kept (§9.1), but it is weak: the sim reads state the hash never mixes — a site's delivered materials,
/// last spring's path prices, the next workplace id — and a save that lost all of them would pass it. So
/// the guards that carry this feature are §9.2 (<b>run a year after loading and match the village that
/// never stopped, hash and log</b>) and §9.4 (<b>every field is saved or named, with its reason</b>).
/// </para>
/// <para>
/// ⛔ <b>Every pose is built by playing</b> — founding, the played opening, years run — never by editing
/// a capture (D419: a round trip posed from its own capture only agrees with itself).
/// </para>
/// </remarks>
public sealed class SaveLoadTests : IDisposable
{
    private readonly ITestOutputHelper _output;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"Kith-saves-{Guid.NewGuid():N}");

    public SaveLoadTests(ITestOutputHelper output)
    {
        _output = output;
        Directory.CreateDirectory(_folder);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // ---------------------------------------------------------------
    //  The poses — each a village played to a moment worth saving at
    // ---------------------------------------------------------------

    /// <summary>Where each pose is saved, and what it is for (§9.2).</summary>
    public static IEnumerable<object[]> Poses() => new[]
    {
        new object[] { "played opening, building and walking (year 1)", 61 },
        new object[] { "played opening, the last tick before spring's re-price (year 3)", (480 * 2) - 1 },
        new object[] { "played opening, winter (year 3)", (480 * 2) + (120 * 3) + 37 },
        new object[] { "played opening, year 6", (480 * 5) + 201 },
        new object[] { "fixture village, winter (year 4)", (480 * 3) + (120 * 3) + 11 },
        new object[] { "established, share-out off (year 5)", (480 * 4) + 66 },

        // ⚠️ The two below were added for zeros (D509): with no pose holding a pending moment or a
        // "nowhere to keep it" latch, dropping either from the save scored 0 reds.
        new object[] { "established, every store closed (year 1)", 300 },
        new object[] { "unattended, emptied, its moment waiting (year 2)", 600 },

        // D565/D572: the day after the first band settled — roofless arrivals with their arrival tick, the one state
        // the nomads add that is not a count.
        new object[] { "fixture village, the day after the first band settled", ((FixtureKnockYear - 1) * 480) + 5 },

        // D590: trade orders, a boat, the neighbours' stocks and a herd, posed — nothing reads them yet (commit 1 of
        // `trade.md §11`), so a year later they are still what was posed and the save must keep every one.
        new object[] { "established, trade and a herd posed (year 2)", 500 },

        // D592: a real barn, its pasture and a herd eating its hay in winter — the herd system across a load and a year.
        new object[] { "established, a barn's herd in winter (year 1)", (120 * 3) + 21 },

        // D595: a post, a barn and a boat tied up mid-visit with orders for goods and beasts — settled before the save,
        // leaving after it, and the next boat scheduled within the loaded year.
        new object[] { "established, a boat in dock (year 1)", 60 },

        // D598: a barn's fenced pasture standing, a herd on it — the walls rebuilt from the barn's facts on load.
        new object[] { "established, a fenced pasture (year 1)", 200 },
    };

    /// <summary>The fixture's first knock, by the same hash the sim uses (`nomads.md §4.1`).</summary>
    private static int FixtureKnockYear =>
        VillageFixtures.Village.NomadsFirstYearFloor
        + NameHash.KnockOffset(VillageFixtures.Village.Seed, 0, VillageFixtures.Village.NomadsFirstYearSpread);

    private static (SimLoop Loop, InMemoryLogSink Log) Played(string pose, int ticks)
    {
        var log = new InMemoryLogSink();
        SimLoop loop;
        if (pose.StartsWith("fixture village, the day after", StringComparison.Ordinal))
        {
            // ⚠️ Fever off for the band's pose (D955): the fixture eats forage alone, and an untended winter fever had emptied two
            // homes by Year 12, so the band moved into them and no arrival was roofless — the one state this pose is for.
            loop = SimFactory.CreatePhase0(VillageFixtures.Village with { FeverDays = 0 }, log);
        }
        else if (pose.StartsWith("fixture", StringComparison.Ordinal))
        {
            loop = SimFactory.CreatePhase0(VillageFixtures.Village, log);
        }
        else if (pose.StartsWith("established, a barn's herd", StringComparison.Ordinal))
        {
            loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
            Workplace barn = HerdTests.RaiseABarn(loop.World);
            HerdTests.GivePasture(loop.World, barn, 40);
            barn.HerdHead = 6;
            loop.World.BarnStoreOf(barn)!.Store.Receive(Goods.Hay, 300);

            // Hay already out on the pasture (D593): a pose holding none would let `hay_put_out` drop from the save
            // unseen (its red check scored zero until this line).
            barn.HayPutOut = 200;
        }
        else if (pose.StartsWith("established, a fenced pasture", StringComparison.Ordinal))
        {
            loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
            Workplace barn = PastureFenceTests.ABarnWithPastureIn(loop.World);
            Assert.True(loop.World.FenceThePasture(barn).Allowed);
            PastureFenceTests.FinishTheFence(loop.World, barn);
            barn.HerdHead = 4;
            loop.World.BarnStoreOf(barn)!.Store.Receive(Goods.Hay, 300);
        }
        else if (pose.StartsWith("established, a boat in dock", StringComparison.Ordinal))
        {
            loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
            TradeBoatTests.PoseABoatInDock(loop);
        }
        else if (pose.StartsWith("established, trade and a herd posed", StringComparison.Ordinal))
        {
            loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
            TradeRowsTests.PoseTradeAndAHerd(loop.World);
        }
        else if (pose.StartsWith("established, every store closed", StringComparison.Ordinal))
        {
            // The player closes every store at tick 40: the next load felled has nowhere to go, and the
            // village says so once — a latch the save must keep, or a loaded village says it twice.
            loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
            loop.Step(40);
            foreach (StoreBuilding store in loop.World.StoreBuildings.ToList())
            {
                Assert.True(loop.World.SetStocking(store, Stocking.Closed).Allowed);
            }

            ticks -= 40;
        }
        else if (pose.StartsWith("unattended", StringComparison.Ordinal))
        {
            // Founded and left: the village is empty within the year, and its moment waits to be read.
            loop = SimFactory.CreatePhase0(ShippedConfig.Load(), log);
        }
        else if (pose.StartsWith("established", StringComparison.Ordinal))
        {
            loop = SimFactory.CreatePhase0(ShippedConfig.Established(), log);
            loop.World.VillageSharesOutWork = false;
        }
        else
        {
            loop = SimFactory.CreatePhase0(ShippedConfig.Load(), log);
            ColdStartTests.PlayTheOpening(loop.World);
        }

        Assert.Equal(480, loop.World.Config.TicksPerYear);
        loop.Step(ticks);
        return (loop, log);
    }

    private static SimLoop Reload(SimLoop loop, ISimLogger? log = null)
    {
        JsonObject document = SaveGame.Capture(loop, "test", "2026-10-05 12:00", "test");
        return SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config, log);
    }

    // ---------------------------------------------------------------
    //  §9.1 — save → load → hash == live
    // ---------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Poses))]
    public void ALoadedVillageHashesAsTheOneSaved(string pose, int ticks)
    {
        (SimLoop loop, _) = Played(pose, ticks);
        SimLoop loaded = Reload(loop);

        Assert.Equal(loop.World.Tick, loaded.World.Tick);
        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(loaded.World));
    }

    // ---------------------------------------------------------------
    //  §9.2 — save → load → a year → the village that never stopped
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐⭐ THE GUARD THAT SEES WHAT THE HASH DOES NOT. A field the sim reads and the save forgot makes the
    /// year diverge — in the hash, or in what the village says. Both are compared, every tick's log line.
    /// </summary>
    [Theory]
    [MemberData(nameof(Poses))]
    public void ALoadedVillageLivesTheYearTheSavedOneLives(string pose, int ticks)
    {
        (SimLoop loop, InMemoryLogSink log) = Played(pose, ticks);
        var loadedLog = new InMemoryLogSink();
        SimLoop loaded = Reload(loop, loadedLog);
        loadedLog.Clear();
        int said = log.Entries.Count;

        for (int t = 0; t < loop.World.Config.TicksPerYear; t++)
        {
            loop.StepOnce();
            loaded.StepOnce();
            if (StateHash.Compute(loop.World) != StateHash.Compute(loaded.World))
            {
                Assert.Fail($"{pose}: the loaded village parted from the saved one at tick {loop.World.Tick}.");
            }
        }

        string[] expected = log.Entries.Skip(said).Select(e => e.ToString()).ToArray();
        string[] actual = loadedLog.Entries.Select(e => e.ToString()).ToArray();
        Assert.True(expected.Length > 100 || loop.World.Population == 0,
            $"{pose}: only {expected.Length} lines in a year — the log comparison would be vacuous.");
        Assert.Equal(expected, actual);
        _output.WriteLine($"{pose}: {expected.Length} log lines and {loop.World.Config.TicksPerYear} hashes the same.");
    }

    /// <summary>The poses pose what they claim to — a guard over a pose that misses its moment is vacuous.</summary>
    [Fact]
    public void ThePosesCatchTheMomentsTheyAreNamedFor()
    {
        (SimLoop building, _) = Played("played opening, building and walking (year 1)", 61);
        Assert.Contains(building.World.Workplaces, w => w.Construction is { } site && !site.IsFinished && site.TotalDelivered > 0);
        Assert.Contains(building.World.Villagers, v => v.Alive && v.LegTicks > Fixed.Zero && v.LegWalked > Fixed.Zero);

        (SimLoop spring, _) = Played("played opening, the last tick before spring's re-price (year 3)", (480 * 2) - 1);
        Assert.True(spring.World.Paths.PathTiles > 0, "no worn path at the re-price pose: last spring's prices are not exercised.");
        Assert.Equal(Season.Winter, spring.World.Clock.Season);

        (SimLoop winter, _) = Played("played opening, winter (year 3)", (480 * 2) + (120 * 3) + 37);
        Assert.Equal(Season.Winter, winter.World.Clock.Season);

        (SimLoop off, _) = Played("established, share-out off (year 5)", (480 * 4) + 66);
        Assert.False(off.World.VillageSharesOutWork);
        Assert.False(Reload(off).World.VillageSharesOutWork);

        (SimLoop closed, _) = Played("established, every store closed (year 1)", 300);
        var said = (bool[])typeof(SimWorld).GetField("_saidThereIsNowhereFor", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(closed.World)!;
        Assert.Contains(true, said);

        (SimLoop emptied, _) = Played("unattended, emptied, its moment waiting (year 2)", 600);
        Assert.Equal(0, emptied.World.Population);
        Assert.NotEmpty(emptied.World.Moments);

        (SimLoop knocked, _) = Played("fixture village, the day after the first band settled", ((FixtureKnockYear - 1) * 480) + 5);
        var arrived = knocked.World.Villagers.Where(v => v.ArrivedAtTick != 0UL).ToList();
        Assert.True(arrived.Count >= 2, "nobody arrived — the pose is not the day after a band settled");
        Assert.All(arrived, v => Assert.False(knocked.World.HouseholdOf(v).HasHome));

        (SimLoop traded, _) = Played("established, trade and a herd posed (year 2)", 500);
        Assert.NotNull(traded.World.Boat);
        Assert.Equal(300, traded.World.TradeKeep.For(Goods.Firewood));
        Assert.Equal(5, traded.World.Workplaces[0].HerdHead);
        // The region posed awake (D594): its three posed animals step back toward the neighbour's six at each season turn.
        Assert.Equal(1UL, traded.World.RegionAwakeSince);
        Assert.InRange(traded.World.NeighbourStocks[0].Animals, 4, traded.World.Config.Neighbours[0].MakesAnimals);

        (SimLoop herded, _) = Played("established, a barn's herd in winter (year 1)", (120 * 3) + 21);
        Assert.Equal(Season.Winter, herded.World.Clock.Season);
        Workplace herd = Assert.Single(herded.World.Workplaces, w => w.Kind == JobKind.Herdsman && !w.IsSite);
        Assert.True(herd.HerdHead > 0, "the herd is gone — the pose saves no herd");
        Assert.True(herded.World.BarnStoreOf(herd)!.Store[Goods.Hay] > 0, "the barn is empty — the pose saves no hay");
        Assert.True(herd.HayPutOut > 0, "no hay out on the pasture — the pose saves none of it");

        (SimLoop docked, _) = Played("established, a boat in dock (year 1)", 60);
        Assert.True(docked.World.BoatIsDocked, "the boat is not tied up — the pose saves no visit");
        Assert.Equal(1, docked.World.BoatsEverCame);
        Assert.NotNull(docked.World.TradeBuyHead);

        (SimLoop fencedIn, _) = Played("established, a fenced pasture (year 1)", 200);
        Workplace fencedBarn = Assert.Single(fencedIn.World.Workplaces, w => w.Kind == JobKind.Herdsman && !w.IsSite);
        Assert.True(fencedBarn.FenceStands, "the pose saves no standing fence");
        Assert.NotEmpty(fencedIn.World.Zones.PastureFenceOf(fencedBarn.Id));
    }

    // ---------------------------------------------------------------
    //  §9.3 — save → load → save gives the same text
    // ---------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Poses))]
    public void SavingALoadedVillageWritesTheSameSave(string pose, int ticks)
    {
        (SimLoop loop, _) = Played(pose, ticks);
        string first = SaveFile.TextOf(SaveGame.Capture(loop, "test", "then", "code"));
        string again = SaveFile.TextOf(SaveGame.Capture(Reload(loop), "test", "then", "code"));
        Assert.Equal(first, again);
    }

    // ---------------------------------------------------------------
    //  §9.4 — every field is saved, or named with its reason
    // ---------------------------------------------------------------

    private enum Kept
    {
        /// <summary>In the save, and compared field by field after a load.</summary>
        Saved,

        /// <summary>Not in the save; rebuilt on load from what is — and compared, so the rebuild is proven.</summary>
        Rebuilt,

        /// <summary>Not in the save and not compared: a cache, a counter or scratch, rebuilt on the first ask.</summary>
        Cache,

        /// <summary>Today's data, never the save's (§4): the config and the catalogues built from it.</summary>
        Data,
    }

    /// <summary>
    /// ⭐⭐ EVERY FIELD OF THE VILLAGE, AND WHAT THE SAVE DOES WITH IT. A field added to any class reachable
    /// from <see cref="SimWorld"/> fails <see cref="EveryFieldIsSavedOrNamed"/> until it is entered here — so
    /// the next slice cannot add state and lose it on load without saying so.
    /// </summary>
    private static readonly Dictionary<string, Kept> Fields = Table(
        (typeof(SimWorld), Kept.Saved, new[]
        {
            "Tick", "Rng", "Moments", "_silencedMoments", "Libraries", "TownHall", "Wells", "FirstGranaryTick", "SaidTheyCanWrite",
            "FoodProducedThisYear", "FoodProducedLastYear", "FoodLedgerYears", "FoodEatenThisYear", "FoodEatenLastYear",
            "FoodEverProduced", "FoodEverBroughtIn", "_foodEverProducedOf", "FoodEverEaten", "AFreeLibraryIsOwed", "AFreeSmithyIsOwed", "GreatLibraryLearned", "AFreeGreatLibraryIsOwed",
            "Monuments", "FountainTicks", "FountainLearned", "AFreeFountainIsOwed", "ShiningRockTicks", "ShiningRockFound",
            "AFreeShiningRockIsOwed", "ShiningRockFinderId", "ShiningRockFoundAtTick", "IronEverMined", // W12
            "Pens", "NextPenId", // the holding pen (`holding-pen.md §6`, D1344)
            "Droves", "NextDroveId", // the drove (`holding-pen.md §5.8`, D1345)
            "_firstRaised", "_firstMasters", "_firstKnown", "_firstBroughtIn", "_firstKept", "_foodSamples", "_sampledIn",
            "_sampledEaten", "RecordsKeptSinceTick", // W13's records (`town-hall.md §12.7`)
            "_oldSamples", "OldKeptSinceTick", // who was old, counted with the food (D1126, `town-hall.md §12.12`)
            "AFirstPathHasWorn", "ATownHallIsOwed", "SaidTheFoundersAreGone", "KnowledgeStates", "LastKnowerIds",
            "Villagers", "Households", "TravelCost", "Map", "Zones", "Paths", "StockLimits", "JobLimits",
            "VillageSharesOutWork", "Workplaces", "StoreBuildings", "GroundStacks", "Carcasses", "CarcassesLeftThisSeason", "_waitingOnTheGround",
            "ShownTheTechTree", "_saidThereIsNowhereFor", "_saidKnowledgeIsAtRisk", "_saidSiteIsWaiting",
            "_nextWorkplaceId", "NeedsMoreResidentialLand", "WorkIsGoingUndone", "WorkSeenUndoneOnce", "_buildingsNamed",
            "LogsEverFelled", "LogsEverSplit", "StoneEverDug", "StoneEverLaid", "IronEverDug", "ToolsEverForged", "IronToolsEverForged",
            "ToolsEverTaken", "WorkActionsBegun", "Seed", "WheatEverReaped", "FlourEverGround", "BreadEverBaked", "LeatherEverHeld", "WoolEverHeld", "CoatsEverSewn",
            "HandcartsEverMade", "WorkshopLearned", "MarketStallLearned", "HouseholdsThatWalkedFar", "BarleyLearned", "OrchardLearned", "RyeLearned", "GardenLearned", "CreameryLearned", "SawpitLearned", "MasonsYardLearned", "KilnLearned", "RoofsLaid", "SmokehouseLearned", "HotMealLearned", "SchoolLearned", "SchoolsAreFull", "CottageLearned", "ManorLearned", "HomesBuiltAs", "RebuildsOlderHomes",
            "Bridges", "BridgeCrossings", "BandsEverKnocked", "BandComing", "CropStandsUntilDay", "NextKnockYear", "Refoundings", "NomadsEnabled", "LettersEnabled",
            "TradeKeep", "TradeBuy", "Boat", "BoatsEverCame", "NeighbourStocks", "RegionAwakeSince", "TradeBuyHead",
            // D1046: the post's orders for the kinds after cattle (`SheepOrderTests.TheSheepOrderAndTheFlocksAreHashedAndSaved`).
            "_buyHeadAfterCattle",
            // W4 (D905): the dead before it are gone — `burials_from`, written in every save (`CemeteryTests`).
            "BurialsFromTick", "AFreeCemeteryIsOwed",
            // W6 piece 2: the village's first illness — herbalism learned (`FeverTests.TheFeverFieldsAreSaved`).
            "FirstIllnessTick",
            // W6 piece 3: the village's first outbreak — the infirmary learned (`InfirmaryTests.TheInfirmaryFieldsAreSaved`).
            "FirstOutbreakTick",
            // W6 (D990): the first fever and the founder who knows herbs (`FoundersChestTests.TheFieldsAreSavedAndAnOldFeverCounts`).
            "FirstFeverTick", "FoundersHealerId",
            // D1385: the founders' chest out of the cart, and whose since the healer died (`FoundersChestTests.TheKeptChestIsHashedAndSaved`).
            "FoundersChestKept", "FoundersChestHousehold",
            // W8 (D1011): drought's gate, its year, the year told and the autumn's withered tiles (`DroughtTests.ItsStateIsSavedAndHashed`).
            "HarvestsRipened", "NextDryYear", "DryYearToldFor", "WitheredTiles",
            // W8 piece 2 (D1017): blight's year, the year told, its crop and the autumn's blackened tiles (`BlightTests.ItsStateIsSavedAndHashed`).
            "NextBlightYear", "BlightToldFor", "BlightCrop", "BlightedTiles",
            // W8 piece 2, build B (D1021): the year fire came, what it burnt or scorched until mended, and the families taken in
            // (`FireTests.ItsStateIsSavedAndHashed`).
            "FireDoneFor", "FireMarks", "TakenIn",
            // The pot's alert waiting for a tavern: what is yet to be told, saved and not hashed (D1395, `KitchenTests`).
            "HotMealAlertIsOwed",
            // The chronicle (D1138, `chronicle.md §5`): statistics, saved and not hashed (`ChronicleTests`).
            "_hardYears", "ChronicleKeptSinceTick",
        }),
        (typeof(SimWorld), Kept.Rebuilt, new[] { "_onTheGround", "_unburied", "DeathsEver", "_graves", "_carried", "_recentBurials", "GraveGeneration", "_childrenOf", "_firstWorkedOutAt" }),
        (typeof(SimWorld), Kept.Data, new[]
        {
            "Config", "GoodsCatalog", "Crops", "JobsCatalog", "TechniquesCatalog", "BuildingsCatalog", "Logger",
            // The batch trades as rows (W1, D792): built from the config, as the jobs are.
            "Batches",
        }),
        (typeof(SimWorld), Kept.Cache, new[]
        {
            // The drove's guard (`holding-pen.md §5.8`, D1345): judging a goal is idempotent, so what the droves last saw is not kept;
            // and the count of roads taken, for the test that none is re-found per tick.
            "_drovesSawBuildings", "_drovesSawZones", "DroveRoutesTaken",
            // 7D (D1243): the garden's vegetables, read off the goods rows once.
            "_gardenVegetables",
            // 7G (D1253): the goods some row is smoked from, read off the goods rows once.
            "_smokedFromGoods",
            // 7H (D1255): a guard against a modder's loop of materials, counting down to 0 before any `WhyNotYet` returns.
            "_materialsAsked",
            // D1134: the newest raise, kept per StandingGeneration — restates the workplaces' saved RaisedAtTick, asked again after a load.
            "_newestRaiseGeneration", "_newestRaiseAt",
            // The longest stride (D1029): worked out once from today's config and catalogue, the view's snap line.
            "_longestStride",
            "_terrainGeneration", "BuildingGeneration", "StandingGeneration", "_standing", "_standingOwner",
            "_standingFootprints", "_standingBuiltAt", "_freeGroundToday", "_freeGroundTodayGeneration",
            // Each standing owner's shape (D1163): rebuilt with the occupancy index, for the yards' reach.
            "_standingShapes",
            // A well's walkable ring (D1116): kept with the occupancy index, rebuilt from the wells on the next ask.
            "_plaza",
            "_freeGroundTodayWalls", "_freeGroundTodayPieces",
            // Every building's door (D621): worked out from the footprint and what stands round it, a loaded village works them out again.
            "_doors", "_doorsStanding", "_doorsWalls", "DoorsWorkedOut",
            // Each barn's fold (D1064): the pasture tile nearest it, worked out again on load and whenever the ground it reads moves.
            "_folds", "_foldsZones", "_foldsStanding", "_foldsWalls", "_foldsTerrain", "FoldsWorkedOut",
            // Each pig barn's wooded tiles (7F, D1249): counted again on load and whenever the paint or the ground moves.
            "_woodedPasture", "_woodedZones", "_woodedTerrain", "WoodedPasturesCounted",
            // The doors in use and their doorsteps (D622), and the trial houses' share of the standing counter it keys on.
            "_doorsInUse", "_doorsInUseStanding", "_doorsInUseWalls", "_trialBumps",
            // The village's piece of today's free ground (D623), cut from the sweep above and rebuilt with it.
            "_villageGround", "_villageGroundFrom", "_plotsAsked", "_trialWalls", "_trialHome", "AlwaysSweepTheWholeValley", "DoorsOnEverySide",
            // The deck index and the bridge ends are derived from the bridges and the sites (D546); the
            // most ever alive is derived from the villagers' arrivals and deaths.
            "_deckCost", "_bridgeLands", "_deckSlow", "_deckWalls", "_bridgeApproach", "_besideABridge", "_bridgeIndexBuiltAt", "_seamPatch", "_seamPatchBuiltAt", "_seamTiles", "_smithyCheckedAt", "_aSmithyStands", "_mostEverAliveFor", "_mostEverAlive",
            // How many times the season's condition walk has run (D555): a count the probe reads, nothing in the sim does.
            "ConditionWalks",
            // Which tiles a dry year leaves watered (D1011): derived from the wells and the river, rebuilt when either changes.
            "_watered", "_wateredBuiltAt", "_wateredTerrainAt",
            // Which hearths a dry summer puts at risk, and what touches them (D1021): derived from the standing and the wells,
            // rebuilt when either changes; whether a builder is at work, asked once a tick.
            "_hearthsAtRisk", "_touchingAHearthAtRisk", "_riskBuiltAt", "_riskTerrainAt", "_builderAskedAt", "_builderAtWork",
            // Which barn's fence holds a tile (D598): rebuilt on load from the barns' fenced tiles and gates.
            "_pastureLocks",
            // Whether the walk under way may raise repairs (D567): set by the caller on every walk, never read between them.
            "_raiseRepairs",
            // The deepest generation born (D721): derived from the villagers, as the most ever alive is.
            "_deepestGenerationFor", "_deepestGeneration",
            // Children left without a school place at the last labour pass (D765): the school roll sets it each pass.
            "ChildrenWaitingForSchool",
            // The river's bank tiles (D779): derived from the terrain, rebuilt when its counter moves.
            "_banks", "_banksBuiltAt",
            // D1284 (`sim-speed.md`): the id lookups' indexes, the living counts, the wells' rings and the knowledge hold —
            // derived from the saved lists, each checked or recounted at its ask, so a loaded village builds them afresh.
            "_workplacesById", "_villagersById", "_householdsById", "_livingByHousehold", "_livingCountedAt", "_livingCountedOf",
            "_wellsRings", "_wellsRingsLaidFrom", "_knowledgeHolds", "_knownHeld", "CheckHeldKnowledge", "HeldAnswersChecked",
            // D1403 (`labour-plan-once.md`): the screen's kept labour plan, what puts it out of date and a count for the guards. The sim
            // never reads it; a loaded village makes one when first asked.
            "_keptPlan", "ChangesOutsideTheTick", "LabourPlansMade",
        }),
        (typeof(Villager), Kept.Saved, new[]
        {
            "Id", "Name", "Surname", "LifespanYears", "_householdId", "PartnerId", "LifeStage", "WorkplaceId",
            "LastWorkplaceId", "PinnedTrade", "JobReason", "WorkNote", "CommuteNote", "BirthTick", "Founder", "AgeYears",
            "Vigour", "Stage", "Hunger", "TicksAtMaxHunger", "Cold", "State", "_position", "LegFrom", "LegTo",
            "LegTarget", "LegTicks", "LegWalked", "Carried", "ErrandX", "ErrandY", "ActionTicksRemaining", "JustAte",
            "_alive", "CauseOfDeath", "DiedAtTick", "WintersSurvived", "TotalGathers", "GathersThisSeason",
            "SplitsThisStint", "ToolUses", "ToolGood", "ForgesThisStint", "DigsThisStint", "Rhythm", "Skills",
            "BatchesThisStint", "FullFor", "FullFrom", "ArrivedAtTick", "ServingSiteId", "CoatDays", "CoatGood", "PushingACart",
            "CartForTheWorks", "Generation", "SchoolId", "SchoolTicks", "BatchTrade",

            // Contentment's tallies (W2, D798–D800) — saved, and hashed since step 4 (D804).
            "ColdDaysThisWinter", "LastColdDay", "ColdWinterHeldUntil", "CommuteTiles", "ContentmentCauses", "SeasonsUnsettled",

            // Gone from the valley (W2 step 5) — `left_at`, written only when set (`ContentmentTests.LeavingIsSavedAndHashed`).
            "LeftAtTick",

            // The tavern (W3, D836) — saved and hashed sparsely (`TavernTests.EveryTavernFieldIsHashedAndSaved`).
            "LastTavernDay", "TavernEveningsThisSeason", "ContentmentComforts", "CarryingPaper", "CameByLetterOf",

            // The chapel's service (7B, D1231) — saved and hashed sparsely (`ChapelTests.EveryServiceFieldIsHashedAndSaved`).
            "LastServiceDay", "ServicesThisSeason",

            // Laid to rest (W4) — `buried_at`, written only when set (`CemeteryTests.LaidToRestLeavesTheListAndIsSavedAndHashed`).
            "BuriedAtTick", "GraveAt", "GravePlace", "CarryingTheDead", "LastGraveVisitTick", "LastMidsummerDay",

            // Health (W6) — saved only when set, so a save from before reads everybody well (`HealthTests.TheHealthFieldsAreSaved`).
            "AteThisSeason", "MealsThisSeason", "PlainSeasons", "PlainOn", "SickDays",

            // Fever (W6 piece 2) — saved only when set (`FeverTests.TheFeverFieldsAreSaved`).
            "FeverDay", "FeverYear", "FeedPenId", "TendedBy", "TendingWhom", "BedAt",

            // The chronicle (D1138) — saved only when set, never hashed (`ChronicleTests.TheChronicleIsSavedAndNotHashed`).
            "ParentIds", "PairedAtTick", "Epitaph",

            // The midwinter fire (D1324) — saved and hashed only when set (`MidwinterFireTests.EveryFieldIsInTheFingerprint`).
            "LastMidwinterFireDay", "HeardSkill", "HeardFrom",

            // Widows and orphans (D1372) — saved only when set; the former partners hashed, the new home not
            // (`FamilyTests.FormerPartnersAreSavedAndHashedAndTheNewHomeSavedOnly`).
            "FormerPartners", "WentToLiveWith", "WentToLiveAtTick",

            // Childhood (D1373) — the parent a child is out with, saved and hashed only when set
            // (`ChildhoodTests.TheParentAndTheHeadStartAreSavedAndHashed`).
            "TagAlongWith",
        }),
        (typeof(Villager), Kept.Cache, new[] { "PacedOnTick", "PaceLeft", "Turns" }),
        // ⭐ The band walking in (D1101), saved whole while it is kept (`NomadWalkInTests.ABandOnTheRoadSurvivesASave…`).
        (typeof(BandOnTheRoad), Kept.Saved, new[] { "Band", "KnockedAt", "InAt", "Edge", "Camp", "Welcomed" }),
        (typeof(NomadBand), Kept.Saved, new[] { "Families" }),
        (typeof(NomadFamily), Kept.Saved, new[] { "Surname", "People" }),
        (typeof(NomadPerson), Kept.Saved, new[] { "Name", "AgeYears", "Adult", "LifespanYears", "Rhythm", "TradeSkillId" }),
        // ⭐ The wandering carter (W11, D1106): his visit under way, his record and the calls, saved under `carter` only once he has a
        // history (`CarterTests.ASaveMidDriveAndWaitingComesBackWhole`).
        (typeof(SimWorld), Kept.Saved, new[]
        {
            "Carter", "CarterRecord", "CarterCallsHeard", "CarterCallsSpent", "CarterLostTechnique", "CarterOneCropSummers",
            "CarterClockFrom", "CarterTaught", "CarterTaughtTheBarn", "_carterOwed",
        }),
        // ⭐ The midwinter fire and the minstrel (D1324): each saved once the village has it (`MidwinterFireTests.ASaveMidFire…`,
        // `MinstrelTests.ASaveMidVisitGoesOnTheSame`).
        (typeof(SimWorld), Kept.Saved, new[] { "MidwinterFire", "Minstrel", "Songs" }),
        (typeof(MidwinterFire), Kept.Saved, new[]
        {
            "FoundYear", "Family", "LastOfThemId", "DarkSince", "LitById", "Year", "At", "Wood", "FromDarkHouses", "PutOut", "Winters",
            "NoneInYear", "NoneBecause",
        }),
        (typeof(Minstrel), Kept.Saved, new[]
        {
            "DrawnById", "DrawnByName", "DrawnBySkill", "DrawnYear", "NextYear", "Visits", "LastYear", "Visit", "Humming", "HummedUntil",
            "HumCarry", "NotHungryUntil", "SpringyUntil",
        }),
        (typeof(MinstrelVisit), Kept.Saved, new[]
        {
            "InSide", "OutSide", "Stand", "Tavern", "Route", "ReachedAt", "Arrived", "ArrivedAt", "Leaving", "Songs", "Chosen",
        }),
        (typeof(SungSong), Kept.Saved, new[] { "Key", "Kind", "Year", "Skill", "Title", "Lines", "Hummed" }),
        (typeof(CarterVisit), Kept.Saved, new[]
        {
            "Call", "CalledFor", "InSide", "OutSide", "Stand", "OnAt", "Route", "ReachedAt", "Reached", "Leaving", "Felled", "Arrived",
            "Greeted", "GreetedAt", "Wares", "Taken",
        }),
        (typeof(CarterMemory), Kept.Saved, new[] { "Year", "Call", "InSide", "Souls", "Elder", "Standing", "GoingUp", "Sold", "SoldTo" }),
        // ⭐ The view's only (D1101): whether a band the sim walked in is skipped by the timed walk-in — a load never replays one.
        (typeof(Villager), Kept.Cache, new[] { "WalkedIn" }),

        // A batch hand's words (W1, D792): derived from their trade's row, put back after the workplaces load.
        (typeof(Villager), Kept.Rebuilt, new[] { "BatchWords" }),
        (typeof(BatchWords), Kept.Rebuilt, new[] { "WalkTo", "Working", "StintWord", "FirstBatch" }),
        (typeof(Household), Kept.Saved, new[]
        {
            "Id", "_surname", "GivenName", "HomePosition", "HomeFacing", "WhyHere", "FencedTiles", "LastBirthYear",
            "DayForAChild", "ToppingUpFood", "ToppingUpFirewood", "Water", "Stockpile", "_memberIds",
            "HomeRaisedAtTick", "HomeRepairedAtTick", "HomeClosed", "HandcartUses", "HomeKind", "KeepsItsHouse", "WalkedFar",
            "FireOutHeldUntil", "DryDaysThisSeason", "LettersWritten", "LastLetterDay", "KinId", "LetterWriterId", "KinAnswered", "AnswerWaiting",
            "Garden", // 7D (D1243): saved only when there is one
            "DarkSince", // since when nobody has lived there (D1324): what the midwinter fire asks; saved only when dark
            "BrickHearth", // a brick hearth (D1274, `materials.md §13.2`; `MaterialsTests.ABrickHearthBurnsAThirdLessFirewood`)
        }),

        // ⭐ The kitchen garden (7D, D1243): every field saved.
        (typeof(Garden), Kept.Saved, new[] { "Beds", "Vegetable", "Year", "Sown", "Ready", "Lifted", "Gathered", "TendedBy" }),
        (typeof(Workplace), Kept.Saved, new[]
        {
            "Id", "Kind", "_name", "BornAs", "_position", "_facing", "ExtentWidth", "ExtentHeight", "Capacity",
            "GatheringRadius", "Mode", "ForgeGood", "MakeGood", "Grows", "WorkerIds", "Construction", "Store", "FieldSixteenthsSown",
            "FieldHandsAtAutumn", "FieldTilesLearned", "FieldWalkWhenLearned", "FieldClearedAtTick",
            "FieldProbedThisYear", "FieldProbeFailed", "StaffingOverride", "QueueRank", "RaisedAtTick", "RepairedAtTick", "Closed",
            "HerdHead", "HerdGrowth", "HayPutOut", "HayCutThisYear", "HerdKind", "ShornThisYear", "FencedTiles", "FenceGate", "FenceStands", "HandcartUses",
            "EveningsThisSeason",

            // The tailor's pick (D1058, `sews_coat`) and how far across the pasture the shearing has got (D1059, `shear_frontier`) —
            // each written only when set (`WoolCoatTests.TheShopsPickIsHashedAndSavedSparsely`, `ShearingTests.TheShearingIsHashedAndSaved`).
            "SewsCoat", "Brews", "Smokes", "ShearFrontier",

            // The building a workplace stands in when it is not its trade's own — a marketer's stall (W14, D854): `raised_as`,
            // written only when set (`MarketStandTests.AStallIsSavedAsAStall`).
            "RaisedAs",

            // A cemetery's keeping this season (W4 step 6) — `tended_days`, written only when set (`CemeteryTests.TheTendingIsSavedAndInTheFingerprint`).
            "TendedDaysThisSeason",
        }),
        // ⭐ The building's history (D1172, `building-history.md §2`): what it made, its roll, the year it was kept from — saved
        // (`BuildingHistoryTests.TheHistoryComesBackFromASave`); the roll's index is the roll's own cache.
        (typeof(Workplace), Kept.Saved, new[] { "_madeEver", "_roll", "KeptSince" }),
        (typeof(Workplace), Kept.Saved, new[] { "RaisedFromSiteId", "DoorAsRaised" }), // saved, never hashed (D1387, D1392; `SiteNumberTests`, `DoorAsRaisedTests`)
        (typeof(RollRow), Kept.Saved, new[] { "VillagerId", "FirstTick", "TicksWorked" }),
        (typeof(Workplace), Kept.Cache, new[] { "_covered", "CachedWoodedTiles", "CachedAtTerrainGeneration", "_rollIndex" }),
        (typeof(StoreBuilding), Kept.Saved, new[]
        {
            "Id", "Kind", "_name", "BornAs", "_position", "_facing", "RaisedAs", "ExtentWidth", "ExtentHeight", "Store",
            "AllowedGoods", "Stocking", "_limits", "RaisedAtTick", "RepairedAtTick", "Closed",
            "RaisedFromSiteId", // the site's number, for the view: saved, never hashed (D1387; `SiteNumberTests`)
            "DoorAsRaised", // the door it was raised with, for the view: saved, never hashed (D1392; `DoorAsRaisedTests`)
        }),
        // D612: the market's starting limit (config) and the village's knowledge (a hook to SimWorld.KnowsOf), handed to a
        // market on every road it enters the world by — raised, founded, loaded. ALoadedMarketKeepsWhatTheSavedOneKept.
        (typeof(StoreBuilding), Kept.Data, new[] { "Catalog", "StartingLimit", "Knows" }),
        (typeof(ConstructionSite), Kept.Saved, new[]
        {
            "Kind", "Name", "ForHouseholdId", "MovingFrom", "Facing", "Demolishing", "Recipe", "_delivered", "WorkDone",
            "BridgeTo", "RebuildsBridge", "Repairing", "FencesBarnId", "RebuildsHome", "AfterAFire",
            "RebuildsChapel", // a chapel rebuilt as a church (7B, D1231; `ChapelTests.TheRebuildAndTheChurchSurviveASave`)
            "RoofsIn", // a re-roofing's good (7H, D1255; `MaterialsTests.TheMaterialsStateIsSavedHashedAndForgotten`)
            "BuildsAHearth", // a brick hearth's site (D1274; `MaterialsTests.ABrickHearthBurnsAThirdLessFirewood`)
            "PavesTiles", // a stretch of road's tiles, in the order they are laid (W9)
            "ClearingAsked", "Gift", // what a site called off gives back (D1223)
        }),
        (typeof(BuildingRecipe), Kept.Saved, new[] { "_materials", "WorkTicks" }),
        (typeof(GeneratedMap), Kept.Saved, new[]
        {
            "_terrain", "_crop", "_youngSapling", "_laidBare", "_planted", "Width", "Height", "MinX", "MinY", "FoundingSite",
            "_everWooded", "_height",
        }),
        // Each tile's steepness (D735): derived once from the heights, so rebuilt on load from the saved heights.
        (typeof(GeneratedMap), Kept.Rebuilt, new[] { "_steepness" }),
        (typeof(ZoneMap), Kept.Saved, new[]
        {
            "_residentialSub", "_workGroundSub", "_harvestSub", "_destroySub", "_plot", "_lane", "_plotByOwner",
            "_laneByOwner", "_walls", "_fenceByOwner", "_gateFrontByOwner", "_gateFronts",
        }),
        (typeof(ZoneMap), Kept.Rebuilt, new[]
        {
            "_residential", "_workGround", "_tilesByOwner", "_harvest", "_residentialCount", "_workGroundCount",
            "_harvestCount", "_destroy", "_destroyCount", "_width", "_height", "_minX", "_minY", "_subWidth",
            "_subHeight", "ResidentialTiles", "_wholeResidential", "_groundByOwner", "HarvestTiles", "_paintedHarvest",
            "DestroyTiles", "_markedToDestroy",

            // A standing pasture fence's edges (D598): rebuilt on load from its barn's facts, never saved itself.
            "_pastureFenceByBarn",
        }),
        (typeof(ZoneMap), Kept.Cache, new[] { "WallGeneration", "Edits" }),
        (typeof(PathWear), Kept.Saved, new[]
        {
            "_wear", "_priceClass", "TroddenTiles", "PathTiles", "RoutesGeneration", "_routesDirty",
            // W9 (`paving.md §4.1`): what is laid and what is staked, and whether the routes have been told of the last change.
            "_paved", "_staked", "_pavingDirty",
        }),
        (typeof(PathWear), Kept.Rebuilt, new[]
        {
            "_width", "_height", "_minX", "_minY", "_ceiling", "_wornAt", "_packedAt", "_holdsFor",
        }),
        (typeof(PathWear), Kept.Cache, new[] { "Generation" }),

        // W9: counted again from the saved layers on load — derived, kept where a tile is laid or staked, never saved.
        (typeof(PathWear), Kept.Rebuilt, new[] { "PavedTiles", "StakedTiles", "UnclaimedStakes" }),
        (typeof(PathWear), Kept.Cache, new[] { "StakesGeneration" }),
        // W11 (D1106, `caravan.md §5.4`): the tiles the carter's wheels marked, saved under `wheeled` while any is; their count
        // counted again from the layer on load.
        (typeof(PathWear), Kept.Saved, new[] { "_wheeled" }),
        (typeof(PathWear), Kept.Rebuilt, new[] { "WheeledTiles" }),
        (typeof(TravelCostField), Kept.Saved, new[] { "_anythingWorn", "_entryCost" }),
        (typeof(TravelCostField), Kept.Rebuilt, new[]
        {
            "_ticksPerBaseTile", "_wornCost", "_packedCost", "_gravelCost", "_cobbleCost",
            // The slope's prices and the dearest step (D735): from the map's saved heights and today's config.
            "_slopePercent", "_largestStep",
        }),
        (typeof(TravelCostField), Kept.Cache, new[]
        {
            // `_map` and `_wear` are the world's own map and wear, compared where they hang; the flow fields
            // and their scratch are a cache; `_builtAtWearGeneration` is saved as whether it is current.
            "_map", "_wear", "_fields", "_obstacles", "_builtAtObstacleGeneration", "_builtAtWallGeneration",
            "_builtAtWearGeneration", "_scratch",
            // The route prices are last spring's wear (saved) with the bridges' decks priced in (D546).
            "_routeCost", "_routeCostBuiltAt",
        }),
        (typeof(Stockpile), Kept.Saved, new[] { "_held", "_produced", "Capacity" }),
        (typeof(SkillProgress), Kept.Saved, new[] { "SkillId", "Ticks", "Work", "Mastered", "MasteredHere", "BesideAMaster", "MasteredAtTick", "AtAParentsSide" }), // beside_a_master written only when set (W5, D922); at_a_parents_side likewise (D1373)
        (typeof(GroundStack), Kept.Saved, new[] { "Position", "Goods", "Amount" }),
        (typeof(Carcass), Kept.Saved, new[] { "Position", "Meat", "RotsAtTick" }),
        (typeof(Moment), Kept.Saved, new[] { "Title", "Body", "WaitsToBeDismissed", "Marks", "Tone", "Key" }), // tone and kind: D1223
        (typeof(Well), Kept.Saved, new[] { "_position", "_facing", "ExtentWidth", "ExtentHeight", "Border", "Name", "Kind", "Draws", "RaisedAtTick", "RepairedAtTick", "Closed" }),
        (typeof(Monument), Kept.Saved, new[] { "_position", "_facing", "ExtentWidth", "ExtentHeight", "Name", "Kind", "RaisedAtTick" }), // W12
        (typeof(Drove), Kept.Saved, new[] { "Id", "Animal", "Head", "From", "Goal", "GoalId", "Route", "ReachedAt", "Reached" }), // D1345
        (typeof(Pen), Kept.Saved, new[] { "Id", "_position", "_facing", "ExtentWidth", "ExtentHeight", "Name", "Kind", "Holds", "RaisedAtTick", "RepairedAtTick", "Closed", "_head", "FeedHay", "FeedBarley", "FeedWheat", "GrainSaidThisWinter" }), // the holding pen (D1344)
        (typeof(Bridge), Kept.Saved, new[] { "Near", "Far", "Kind", "Name", "RaisedAtTick", "RepairedAtTick", "Crossings", "CrossingsThisYear", "Closed", "KeptOpenBecause" }),
        (typeof(Bridge), Kept.Cache, new[] { "_tiles" }),
        (typeof(TownHall), Kept.Saved, new[] { "DoorAsRaised", "_position", "_facing", "ExtentWidth", "ExtentHeight", "Name", "RaisedAtTick", "RepairedAtTick" }),
        (typeof(Library), Kept.Saved, new[] { "DoorAsRaised", "_position", "_facing", "ExtentWidth", "ExtentHeight", "Name", "Shelves", "Records", "RaisedAtTick", "RepairedAtTick", "Closed", "Kind" }), // kind written only for the great library (W5)
        (typeof(StockLimits), Kept.Saved, new[] { "_limits" }),
        (typeof(StockLimits), Kept.Cache, new[] { "Edits" }), // counters the kept labour plan watches, D1403
        (typeof(TradeBoat), Kept.Saved, new[] { "NeighbourId", "AppearsAtTick", "DocksAtTick", "LeavesAtTick", "HeadLeftAboard", "GoodsLeftAboard", "WaitedDays" }), // D1051, D1054, D1364 (`AskTheBoatToWaitTests`): `SheepOrderTests.WhatIsLeftAboardIsHashedAndSaved`, `TradeBoatTests.TheGoodsLeftAboardAreHashedAndSaved`
        (typeof(NeighbourStock), Kept.Saved, new[] { "Held", "Animals", "Herds", "OverSince" }), // herds after cattle, W10; the stamps, D1363
        (typeof(JobLimits), Kept.Saved, new[] { "_targets" }),
        (typeof(JobLimits), Kept.Cache, new[] { "Edits" }));

    /// <summary>
    /// ⭐⭐ §9.4. Every instance field of every class reachable from <see cref="SimWorld"/> through what is
    /// saved or rebuilt is in <see cref="Fields"/> — and the table names nothing that is not there.
    /// </summary>
    [Fact]
    public void EveryFieldIsSavedOrNamed()
    {
        var unnamed = new List<string>();
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>();
        queue.Enqueue(typeof(SimWorld));
        while (queue.Count > 0)
        {
            Type type = queue.Dequeue();
            if (!seen.Add(type))
            {
                continue;
            }

            foreach (FieldInfo field in InstanceFields(type))
            {
                string key = $"{type.Name}.{NameOf(field)}";
                if (!Fields.TryGetValue(key, out Kept kept))
                {
                    unnamed.Add($"{key} : {field.FieldType.Name}");
                    continue;
                }

                if (kept is Kept.Saved or Kept.Rebuilt)
                {
                    foreach (Type inner in TypesIn(field.FieldType))
                    {
                        queue.Enqueue(inner);
                    }
                }
            }
        }

        Assert.True(unnamed.Count == 0,
            "Fields the save neither saves nor names — save them, or enter them in SaveLoadTests.Fields with "
            + "their reason:\n  " + string.Join("\n  ", unnamed));

        // And the table does not name a field that has gone, which would be a reason nobody can check.
        var stale = Fields.Keys.Where(key => !seen.Any(t => key.StartsWith(t.Name + ".", StringComparison.Ordinal)
            && InstanceFields(t).Any(f => $"{t.Name}.{NameOf(f)}" == key))).ToList();
        Assert.True(stale.Count == 0, "SaveLoadTests.Fields names fields that are not there:\n  " + string.Join("\n  ", stale));
    }

    /// <summary>
    /// ⭐ §9.4's other half: every field the table says is saved or rebuilt <b>is</b> — compared field by field,
    /// deep, between the village saved and the village loaded.
    /// </summary>
    [Theory]
    [MemberData(nameof(Poses))]
    public void EverySavedFieldComesBackAsItWas(string pose, int ticks)
    {
        (SimLoop loop, _) = Played(pose, ticks);
        SimLoop loaded = Reload(loop);

        var differences = new List<string>();
        Compare(loop.World, loaded.World, "world", differences, new HashSet<object>(ReferenceEqualityComparer.Instance));
        Assert.True(differences.Count == 0, $"{pose}:\n  " + string.Join("\n  ", differences.Take(20)));
    }

    // ---------------------------------------------------------------
    //  §9.5 — refusals, in words, and never a half-loaded village
    // ---------------------------------------------------------------

    private string Saved(Action<JsonObject>? change = null)
    {
        (SimLoop loop, _) = Played("fixture village, winter (year 4)", 300);
        JsonObject document = SaveGame.Capture(loop, "0.0.1", "2026-10-05 12:00", NewGame.ShareCode(
            loop.World.Config, NewGame.Defaults(loop.World.Config, loop.World.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        change?.Invoke(document);
        string path = Path.Combine(_folder, $"{Guid.NewGuid():N}{SaveFile.Extension}");
        SaveFile.Write(path, document);
        return path;
    }

    [Fact]
    public void ASoundSaveOpens()
    {
        SaveOpened opened = SaveFile.Open(Saved(), VillageFixtures.Village);
        Assert.Null(opened.Refusal);
        Assert.NotNull(opened.Loop);
        Assert.Equal(300UL, opened.Header!.Tick);
    }

    /// <summary>
    /// ⭐ D1004: a carcass and the season's count ride in the save as optional keys — a village with one hashes the same when
    /// loaded, and a save written without them (every save before D1004) opens with none, so no save Joe has is refused.
    /// </summary>
    [Fact]
    public void ACarcassComesBackAsItWentAndAnOlderSaveHasNone()
    {
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village);
        loop.Step(10);
        loop.World.LeaveACarcass(new GridPos(3, 4), 900);
        SimLoop loaded = Reload(loop);
        Carcass carcass = Assert.Single(loaded.World.Carcasses);
        Assert.Equal(new GridPos(3, 4), carcass.Position);
        Assert.Equal(900, carcass.Meat);
        Assert.Equal(loop.World.Carcasses[0].RotsAtTick, carcass.RotsAtTick);
        Assert.Equal(1, loaded.World.CarcassesLeftThisSeason);
        Assert.Equal(StateHash.Compute(loop.World), StateHash.Compute(loaded.World));

        // An older save: the same village's document with neither key at all.
        JsonObject document = SaveGame.Capture(loop, "test", "2026-11-30 12:00", "test");
        JsonObject village = document["world"]!.AsObject();
        Assert.True(village.Remove("carcasses") && village.Remove("carcasses_left_this_season"));
        SimLoop older = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(document))!.AsObject(), loop.World.Config);
        Assert.Empty(older.World.Carcasses);
        Assert.Equal(0, older.World.CarcassesLeftThisSeason);
    }

    /// <summary>
    /// ⭐ The view's own section (`hud.md §8.3`, D880): what the player has looked at — the bar's "new" marks — rides in the
    /// save beside the village, untouched by the sim and never hashed, and comes back out as it went in. A save without
    /// one (every save before D880) opens with none.
    /// </summary>
    [Fact]
    public void TheViewsSectionComesBackAsItWentAndAnOlderSaveHasNone()
    {
        var view = new JsonObject { ["seen"] = new JsonArray("category:Works", "building:3") };
        SaveOpened opened = SaveFile.Open(Saved(doc => doc["view"] = view.DeepClone()), VillageFixtures.Village);
        Assert.Null(opened.Refusal);
        Assert.NotNull(opened.View);
        Assert.Equal(view.ToJsonString(), opened.View!.ToJsonString());

        SaveOpened older = SaveFile.Open(Saved(), VillageFixtures.Village);
        Assert.Null(older.Refusal);
        Assert.Null(older.View);
    }

    [Fact]
    public void AnotherFormatIsRefusedNamingTheBuildThatWroteIt()
    {
        string path = Saved(doc => { doc["format"] = 99; doc["build"] = "0.0.3"; });
        SaveOpened opened = SaveFile.Open(path, VillageFixtures.Village);
        Assert.Null(opened.Loop);
        Assert.Equal("Saved by build 0.0.3, whose saves this build cannot read.", opened.Refusal);
        Assert.False(File.Exists(path + SaveFile.BrokenSuffix), "a sound save of another format is not damage");
    }

    public static IEnumerable<object[]> Damage() => new[]
    {
        new object[] { "cut short" },
        new object[] { "not gzip" },
        new object[] { "not JSON" },
        new object[] { "a key missing" },
        new object[] { "a key written twice" },
        new object[] { "a wrong type" },
    };

    [Theory]
    [MemberData(nameof(Damage))]
    public void ADamagedSaveIsRefusedAndKeptAsBad(string damage)
    {
        string path = Saved(damage switch
        {
            "a key missing" => doc => doc["world"]!["villagers"]![0]!.AsObject().Remove("hunger"),
            "a wrong type" => doc => doc["world"]!["villagers"]![0]!["hunger"] = "hungry",
            _ => null,
        });

        byte[] gz = File.ReadAllBytes(path);
        string text = Unzip(gz);
        switch (damage)
        {
            case "cut short":
                File.WriteAllBytes(path, gz[..(gz.Length / 2)]);
                break;
            case "not gzip":
                File.WriteAllText(path, text);
                break;
            case "not JSON":
                File.WriteAllBytes(path, Zip("nonsense"));
                break;
            case "a key written twice":
                // ⚠️ The format is read from the build, never typed: a typed `1` matched nothing the day the
                // format went to 2 (D522), and the save loaded whole — the guard against a duplicate key
                // tested no duplicate.
                string format = $"\"format\": {SaveGame.Format},";
                Assert.Contains(format, text, StringComparison.Ordinal);
                File.WriteAllBytes(path, Zip(text.Replace(format, format + "\n  " + format, StringComparison.Ordinal)));
                break;
        }

        byte[] before = File.ReadAllBytes(path);
        SaveOpened opened = SaveFile.Open(path, VillageFixtures.Village);

        Assert.Null(opened.Loop);
        Assert.Equal($"This save can't be read — it's damaged. A copy was kept as {Path.GetFileName(path)}{SaveFile.BrokenSuffix}.", opened.Refusal);
        Assert.Equal(before, File.ReadAllBytes(path + SaveFile.BrokenSuffix));
        Assert.NotNull(opened.Detail);
        _output.WriteLine($"{damage}: {opened.Detail}");
    }

    [Fact]
    public void ASaveHoldingWhatTheDataNoLongerHasIsRefusedNamingIt()
    {
        string path = Saved(doc => doc["world"]!["workplaces"]![0]!["kind"] = "Smokehouse");
        SaveOpened opened = SaveFile.Open(path, VillageFixtures.Village);

        Assert.Null(opened.Loop);
        Assert.Equal("This save holds “Smokehouse”, which this game no longer has, so it can't be opened.", opened.Refusal);
        Assert.False(File.Exists(path + SaveFile.BrokenSuffix), "a sound save over changed data is not damage");
    }

    /// <summary>
    /// ⭐ A save from before a building kind was appended still opens (D598: the pasture fence arrived inside format 8) —
    /// and one that knows a kind this data has lost is still refused.
    /// </summary>
    [Fact]
    public void ASaveFromBeforeAnAppendedKindOpensAndOneFromLostDataDoesNot()
    {
        string older = Saved(doc =>
        {
            var named = doc["world"]!["buildings_named"]!.AsArray();
            named.RemoveAt(named.Count - 1);
        });
        Assert.NotNull(SaveFile.Open(older, VillageFixtures.Village).Loop);

        string newer = Saved(doc => doc["world"]!["buildings_named"]!.AsArray().Add(0));
        SaveOpened refused = SaveFile.Open(newer, VillageFixtures.Village);
        Assert.Null(refused.Loop);
        Assert.Contains("different list of buildings", refused.Refusal, StringComparison.Ordinal);
    }

    /// <summary>
    /// ⭐ A save from before a technique was appended still opens, the new one unknown (D933: W5 appended seven inside format
    /// 13 and every save Joe had was refused, *"a different list of techniques"*) — and one that knows a technique this data has
    /// lost is still refused.
    /// </summary>
    [Fact]
    public void ASaveFromBeforeAnAppendedTechniqueOpensAndOneFromLostDataDoesNot()
    {
        string older = Saved(doc =>
        {
            var knowledge = doc["world"]!["knowledge"]!.AsArray();
            knowledge.RemoveAt(knowledge.Count - 1);
            knowledge[^1] = new JsonObject { ["state"] = "Established", ["last_knower"] = 5 };
        });
        SaveOpened opened = SaveFile.Open(older, VillageFixtures.Village);
        Assert.Null(opened.Refusal);
        SimWorld world = opened.Loop!.World;
        int last = world.KnowledgeStates.Length - 1;
        Assert.Equal(KnowledgeState.Unknown, world.KnowledgeStates[last]);
        Assert.Equal(0, world.LastKnowerIds[last]);
        Assert.Equal(KnowledgeState.Established, world.KnowledgeStates[last - 1]);
        Assert.Equal(5, world.LastKnowerIds[last - 1]);

        string newer = Saved(doc => doc["world"]!["knowledge"]!.AsArray()
            .Add(new JsonObject { ["state"] = "Unknown", ["last_knower"] = 0 }));
        SaveOpened refused = SaveFile.Open(newer, VillageFixtures.Village);
        Assert.Null(refused.Loop);
        Assert.Contains("different list of techniques", refused.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void ASaveThatIsNotThereSaysSo()
    {
        SaveOpened opened = SaveFile.Open(Path.Combine(_folder, "gone.save"), VillageFixtures.Village);
        Assert.Null(opened.Loop);
        Assert.Equal("That save is not there any more.", opened.Refusal);
    }

    // ---------------------------------------------------------------
    //  The list's read — the head of the file, never the village (D805, `title-and-pause.md §5.2`)
    // ---------------------------------------------------------------

    /// <summary>
    /// ⭐ The load list reads a save's header without reading its village: the village here is not JSON at all, and
    /// the list still names the save — while <see cref="SaveFile.Open"/> refuses it, so the damage is real.
    /// </summary>
    /// <remarks>
    /// Joe's pause screen froze for 830 ms reading 439 saves whole to list them (D805). Today's read of every one of
    /// them reaches <c>"world"</c> inside its first 16 KB, which is what lets the head stand for the file.
    /// </remarks>
    [Fact]
    public void TheListReadsTheHeadAndNeverTheVillage()
    {
        string path = Saved();
        string text = Unzip(File.ReadAllBytes(path));
        int world = text.IndexOf("\"world\"", StringComparison.Ordinal);
        Assert.True(world > 0, "the save has a world member");
        File.WriteAllBytes(path, Zip(text[..world] + "\"world\": { this is not a village"));

        SaveOpened listed = SaveFile.ReadHeader(path);
        Assert.Null(listed.Refusal);
        Assert.Equal(300UL, listed.Header!.Tick);
        Assert.Equal(SaveGame.Format, listed.Header.Format);
        Assert.Equal("0.0.1", listed.Header.Build);

        SaveOpened opened = SaveFile.Open(path, VillageFixtures.Village);
        Assert.Null(opened.Loop);
        Assert.StartsWith("This save can't be read — it's damaged.", opened.Refusal, StringComparison.Ordinal);
    }

    /// <summary>
    /// A head that does not reach <c>"world"</c> is read whole, as before D805 — so a header written after the village,
    /// or one longer than the head, still lists.
    /// </summary>
    [Theory]
    [InlineData("the village first")]
    [InlineData("a header longer than the head")]
    public void AHeadThatDoesNotReachTheWorldIsReadWhole(string shape)
    {
        string path = shape == "a header longer than the head"
            ? Saved(doc => doc["village_name"] = new string('a', SaveFile.HeadBytes + 1000))
            : Saved();
        if (shape == "the village first")
        {
            JsonObject written = JsonNode.Parse(Unzip(File.ReadAllBytes(path)))!.AsObject();
            var reordered = new JsonObject { ["world"] = written["world"]!.DeepClone() };
            foreach (KeyValuePair<string, JsonNode?> member in written.Where(m => m.Key != "world"))
            {
                reordered[member.Key] = member.Value?.DeepClone();
            }

            SaveFile.Write(path, reordered);
            Assert.StartsWith("{\n  \"world\"", Unzip(File.ReadAllBytes(path)).ReplaceLineEndings("\n"), StringComparison.Ordinal);
        }

        SaveOpened listed = SaveFile.ReadHeader(path);
        Assert.Null(listed.Refusal);
        Assert.Equal(300UL, listed.Header!.Tick);
        if (shape == "a header longer than the head")
        {
            Assert.Equal(SaveFile.HeadBytes + 1000, listed.Header.VillageName!.Length);
        }
    }

    /// <summary>
    /// The list refuses what it refused before D805, in the same words and keeping no <c>.bad</c> copy — every damage
    /// <see cref="ADamagedSaveIsRefusedAndKeptAsBad"/> poses, another format, and a file gone. ⚠️ <b>Except a file cut
    /// short after its header</b>: it now lists, and <see cref="SaveFile.Open"/> refuses it when it is picked
    /// (`title-and-pause.md §5.2`, the one thing the head read changes). A key missing or a wrong type in the village
    /// always listed — the header's six fields are all the list ever read.
    /// </summary>
    [Theory]
    [InlineData("cut short", false)]
    [InlineData("not gzip", true)]
    [InlineData("not JSON", true)]
    [InlineData("a key missing", false)]
    [InlineData("a key written twice", true)]
    [InlineData("a wrong type", false)]
    public void TheListRefusesWhatItRefusedBefore(string damage, bool refusedOnTheList)
    {
        string path = Saved(damage switch
        {
            "a key missing" => doc => doc["world"]!["villagers"]![0]!.AsObject().Remove("hunger"),
            "a wrong type" => doc => doc["world"]!["villagers"]![0]!["hunger"] = "hungry",
            _ => null,
        });

        byte[] gz = File.ReadAllBytes(path);
        string text = Unzip(gz);
        string format = $"\"format\": {SaveGame.Format},";
        switch (damage)
        {
            case "cut short":
                File.WriteAllBytes(path, gz[..(gz.Length / 2)]);
                break;
            case "not gzip":
                File.WriteAllText(path, text);
                break;
            case "not JSON":
                File.WriteAllBytes(path, Zip("nonsense"));
                break;
            case "a key written twice":
                Assert.Contains(format, text, StringComparison.Ordinal);
                File.WriteAllBytes(path, Zip(text.Replace(format, format + "\n  " + format, StringComparison.Ordinal)));
                break;
        }

        SaveOpened listed = SaveFile.ReadHeader(path);
        Assert.False(File.Exists(path + SaveFile.BrokenSuffix), "the list keeps no .bad copy");
        if (refusedOnTheList)
        {
            Assert.Equal("This save can't be read — it's damaged.", listed.Refusal);
            Assert.Null(listed.Header);
            Assert.NotNull(listed.Detail);
        }
        else
        {
            Assert.Null(listed.Refusal);
            Assert.Equal(300UL, listed.Header!.Tick);
            Assert.NotNull(SaveFile.Open(path, VillageFixtures.Village).Refusal);
        }
    }

    [Fact]
    public void TheListNamesTheBuildOfAnotherFormatAndAFileGone()
    {
        string path = Saved(doc => { doc["format"] = 99; doc["build"] = "0.0.3"; });
        SaveOpened other = SaveFile.ReadHeader(path);
        Assert.Equal("Saved by build 0.0.3, whose saves this build cannot read.", other.Refusal);
        Assert.Equal(99, other.Header!.Format);
        Assert.Equal($"{path}: format 99, where this build reads {SaveGame.Format}.", other.Detail);

        SaveOpened gone = SaveFile.ReadHeader(Path.Combine(_folder, "gone.save"));
        Assert.Equal("That save is not there any more.", gone.Refusal);
    }

    // ---------------------------------------------------------------
    //  §9.6 — writing
    // ---------------------------------------------------------------

    [Fact]
    public void WritingLeavesNoPartBehindAndReplacesTheOldSave()
    {
        string path = Saved();
        string again = Saved();
        File.Move(again, path, overwrite: true);
        SaveFile.Write(path, SaveGame.Capture(Played("fixture village, winter (year 4)", 10).Loop, "0.0.1", "now", "code"));

        Assert.Equal(10UL, SaveFile.ReadHeader(path).Header!.Tick);
        Assert.Empty(Directory.GetFiles(_folder, "*" + SaveFile.PartSuffix));
    }

    [Fact]
    public void AutosavesKeepTheNewestThree()
    {
        SimLoop loop = Played("fixture village, winter (year 4)", 0).Loop;
        for (int n = 1; n <= 5; n++)
        {
            loop.Step(10);
            SaveFile.WriteAutosave(_folder, SaveGame.Capture(loop, "0.0.1", "now", "code"), keep: 3);
        }

        Assert.Equal(50UL, SaveFile.ReadHeader(SaveFile.AutosavePath(_folder, 1)).Header!.Tick);
        Assert.Equal(40UL, SaveFile.ReadHeader(SaveFile.AutosavePath(_folder, 2)).Header!.Tick);
        Assert.Equal(30UL, SaveFile.ReadHeader(SaveFile.AutosavePath(_folder, 3)).Header!.Tick);
        Assert.False(File.Exists(SaveFile.AutosavePath(_folder, 4)));
        Assert.Equal(3, Directory.GetFiles(_folder).Length);
    }

    // ---------------------------------------------------------------
    //  §9.7 — a faulted village is never saved
    // ---------------------------------------------------------------

    private sealed class Throws : ISimSystem
    {
        public string Name => "throws";

        public void Execute(SimWorld world) => throw new InvalidOperationException("a test's fault");
    }

    [Fact]
    public void AFaultedVillageRefusesToSave()
    {
        var loop = new SimLoop(SimWorld.Create(VillageFixtures.Village), new ISimSystem[] { new Throws() });
        Assert.Throws<SimSystemException>(() => loop.StepOnce());

        InvalidOperationException refused = Assert.Throws<InvalidOperationException>(
            () => SaveGame.Capture(loop, "0.0.1", "now", "code"));
        Assert.Contains("cannot be saved", refused.Message, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------
    //  Reflection, kept here so the guard reads as one piece
    // ---------------------------------------------------------------

    private static Dictionary<string, Kept> Table(params (Type Type, Kept Kept, string[] Names)[] rows)
    {
        var table = new Dictionary<string, Kept>(StringComparer.Ordinal);
        foreach ((Type type, Kept kept, string[] names) in rows)
        {
            foreach (string name in names)
            {
                table.Add($"{type.Name}.{name}", kept);
            }
        }

        return table;
    }

    private static IEnumerable<FieldInfo> InstanceFields(Type type) =>
        type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

    /// <summary>A field's name as written — an auto-property's backing field by its property's name.</summary>
    private static string NameOf(FieldInfo field) =>
        field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>', StringComparison.Ordinal)] : field.Name;

    /// <summary>The sim's own classes a field holds — itself, or what its list, array or dictionary holds.</summary>
    private static IEnumerable<Type> TypesIn(Type type)
    {
        if (type.IsArray)
        {
            return TypesIn(type.GetElementType()!);
        }

        if (type.IsGenericType)
        {
            return type.GetGenericArguments().SelectMany(TypesIn);
        }

        return type.Assembly == typeof(SimWorld).Assembly && type.IsClass ? new[] { type } : Array.Empty<Type>();
    }

    private static void Compare(object? expected, object? actual, string path, List<string> differences, HashSet<object> walked)
    {
        if (expected is null || actual is null)
        {
            if (!ReferenceEquals(expected, actual))
            {
                differences.Add($"{path}: {Show(expected)} saved, {Show(actual)} loaded");
            }

            return;
        }

        Type type = expected.GetType();
        if (type != actual.GetType())
        {
            differences.Add($"{path}: a {type.Name} saved, a {actual.GetType().Name} loaded");
            return;
        }

        if (type.IsValueType || expected is string)
        {
            if (!expected.Equals(actual))
            {
                differences.Add($"{path}: {Show(expected)} saved, {Show(actual)} loaded");
            }

            return;
        }

        if (!walked.Add(expected))
        {
            return;
        }

        if (expected is IDictionary saved && actual is IDictionary loaded)
        {
            var keys = saved.Keys.Cast<object>().Select(k => k.ToString()!).OrderBy(k => k, StringComparer.Ordinal).ToList();
            var theirs = loaded.Keys.Cast<object>().Select(k => k.ToString()!).OrderBy(k => k, StringComparer.Ordinal).ToList();
            if (!keys.SequenceEqual(theirs))
            {
                differences.Add($"{path}: keys [{string.Join(", ", keys)}] saved, [{string.Join(", ", theirs)}] loaded");
                return;
            }

            foreach (object key in saved.Keys)
            {
                Compare(saved[key], loaded[key], $"{path}[{key}]", differences, walked);
            }

            return;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() is Type set
            && (set == typeof(HashSet<>) || set == typeof(SortedSet<>)))
        {
            var mine = ((IEnumerable)expected).Cast<object>().Select(o => o.ToString()!).OrderBy(s => s, StringComparer.Ordinal);
            var yours = ((IEnumerable)actual).Cast<object>().Select(o => o.ToString()!).OrderBy(s => s, StringComparer.Ordinal);
            if (!mine.SequenceEqual(yours))
            {
                differences.Add($"{path}: a different set");
            }

            return;
        }

        if (expected is IList list && actual is IList other)
        {
            if (list.Count != other.Count)
            {
                differences.Add($"{path}: {list.Count} saved, {other.Count} loaded");
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                Compare(list[i], other[i], $"{path}[{i}]", differences, walked);
            }

            return;
        }

        foreach (FieldInfo field in InstanceFields(type))
        {
            if (Fields.TryGetValue($"{type.Name}.{NameOf(field)}", out Kept kept) && kept is Kept.Saved or Kept.Rebuilt)
            {
                Compare(field.GetValue(expected), field.GetValue(actual), $"{path}.{NameOf(field)}", differences, walked);
            }
        }
    }

    private static string Show(object? value) => value switch
    {
        null => "null",
        string text => $"\"{text}\"",
        _ => value.ToString() ?? "?",
    };

    private static string Unzip(byte[] gz)
    {
        using var zipped = new GZipStream(new MemoryStream(gz), CompressionMode.Decompress);
        using var reader = new StreamReader(zipped, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static byte[] Zip(string text)
    {
        using var memory = new MemoryStream();
        using (var zipped = new GZipStream(memory, CompressionLevel.Optimal))
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            zipped.Write(bytes, 0, bytes.Length);
        }

        return memory.ToArray();
    }
}

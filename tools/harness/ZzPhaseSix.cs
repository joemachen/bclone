using System.Reflection;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Logging;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// Phase 6's exit gate, item 2 (DESIGN §4, D751; `specs/phase-6-golden.md`): which Phase 6 systems does each pinned village golden
// actually reach? D642's harness again, for the Phase 6 systems: each golden's village replayed exactly as its test builds it, its
// final hash asserted against the golden's own constant (so the run counted IS the run pinned), and what every Phase 6 system did
// counted along the way — the school, contentment and departures, the diet and health, fever and its herbalist, the infirmary's
// beds, the water need, drought, fire, blight, sheep and wool, the carter, the two gifts. Where a golden's loop is private to its
// test (the farm, the tavern, the cemetery) the test's own method is called by reflection and only the end state is read; those
// lines say `end-only`. Prints ZZ6 lines. Copy into the test project, `-c Release --filter ZzPhaseSix`, delete.
public sealed class ZzPhaseSix
{
    private readonly ITestOutputHelper _output;

    public ZzPhaseSix(ITestOutputHelper output) => _output = output;

    [Theory]
    [InlineData("fixture50")]
    [InlineData("shipped50")]
    [InlineData("fixture50-noskill")]
    [InlineData("shipped50-noskill")]
    [InlineData("farm20")]
    [InlineData("phase5")]
    [InlineData("departure")]
    [InlineData("rundown")]
    [InlineData("fever")]
    [InlineData("beds")]
    [InlineData("fetch")]
    [InlineData("tavern")]
    [InlineData("burying")]
    [InlineData("p6")]
    public void ZzPhaseSixReach(string run)
    {
        if (run == "p6")
        {
            foreach (string seed in (Environment.GetEnvironmentVariable("ZZ_SEEDS") ?? "12345").Split(','))
            {
                Environment.SetEnvironmentVariable("ZZ_SEED", seed);
                Marked.Clear();
                var each = new Seen();
                (SimWorld w, ulong h, _, string how6) = PhaseSixPose(each);
                each.End(w);
                _output.WriteLine($"ZZ6 p6:{seed} {how6} year={w.Clock.Year} hash={h}");
                foreach (string line in each.Lines())
                {
                    _output.WriteLine($"ZZ6 p6:{seed} {line}");
                }

                _output.WriteLine($"ZZ6 p6:{seed} marked {string.Join(" ", Marked)}");
            }

            return;
        }

        var seen = new Seen();
        (SimWorld world, ulong hash, ulong golden, string how) = run switch
        {
            "fixture50" => Plain(VillageFixtures.Village, 50, seen, false, Const(typeof(StockLimitTests), "FixtureFiftyYearHash")),
            "shipped50" => Plain(ShippedConfig.EstablishedWithNoLimitsSet(), 50, seen, false, Const(typeof(StockLimitTests), "ShippedFiftyYearHash")),
            "fixture50-noskill" => Plain(NoSkill(VillageFixtures.Village), 50, seen, true, 1242928419117727620UL),
            "shipped50-noskill" => Plain(NoSkill(ShippedConfig.Established()), 50, seen, true, 9182360616620533693UL),
            "farm20" => Farm(),
            "phase5" => PhaseFive(seen),
            "departure" => Departure(seen),
            "rundown" => RunDown(seen),
            "fever" => Fever(seen),
            "beds" => Beds(seen),
            "fetch" => Fetch(seen),
            "tavern" => Tavern(),
            "burying" => Burying(),
            "p6" => PhaseSixPose(seen),
            _ => throw new ArgumentException(run),
        };

        seen.End(world);
        _output.WriteLine($"ZZ6 {run} {how} year={world.Clock.Year} hash={hash} golden={golden} match={hash == golden}");
        foreach (string line in seen.Lines())
        {
            _output.WriteLine($"ZZ6 {run} {line}");
        }

        if (run == "p6")
        {
            _output.WriteLine($"ZZ6 {run} marked {string.Join(" ", Marked)}");
            return;
        }

        Assert.Equal(golden, hash);
    }

    // ---------------------------------------------------------------- the runs, each as its test builds it

    private static (SimWorld, ulong, ulong, string) Plain(SimConfig config, int years, Seen seen, bool noSkill, ulong golden)
    {
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        Step(loop, config.TicksPerYear * years, seen);
        ulong hash = noSkill ? StateHash.ComputeIgnoringSkills(loop.World) : StateHash.Compute(loop.World);
        return (loop.World, hash, golden, "per-tick");
    }

    private static (SimWorld, ulong, ulong, string) Farm()
    {
        object?[] args = { null };
        var world = (SimWorld)typeof(FarmGoldenTests).GetMethod("RunTheScenario", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, args)!;
        return (world, StateHash.Compute(world), Const(typeof(FarmGoldenTests), "SeamGoldenHash"), "end-only");
    }

    // PhaseFiveGoldenTests.PoseAndStep, copied line for line (its loop is private), with the counting added.
    private static (SimWorld, ulong, ulong, string) PhaseFive(Seen seen)
    {
        SimConfig config = ShippedConfig.Established();
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Assert.True(world.Mark(BuildingKind.Farmhouse, FarmFixtures.ClearGroundNear(world)).Allowed);
        FoodChainTests.RaiseA(world, BuildingKind.Mill);
        FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        Workplace quarry = QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        QuarryTests.GiveItRock(world, quarry, 6);
        Workplace mine = MineTests.RaiseAMine(world, MineTests.TheNearestReachable(world, Terrain.IronDeposit));
        MineTests.GiveItIron(world, mine, 6);
        ToolsTests.RaiseASmithy(world);
        ObstacleTests.RaiseAWellNearTheFounding(world);
        TradeTests.RaiseAPost(world);
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 20);
        world.TradeKeep.Set(Goods.Firewood, 100);
        world.TradeBuy.Set(Goods.Stone, 50);
        Assert.True(world.SetTradeBuyHead(4).Allowed);

        Workplace? farm = null;
        Bridge? bridge = null;
        for (int t = 0; t < 20 * config.TicksPerYear; t++)
        {
            loop.StepOnce();
            seen.Tick(world);
            if (farm is null && world.Workplaces.FirstOrDefault(w => w.Kind == JobKind.Farmer && !w.IsSite) is Workplace stood)
            {
                farm = stood;
                FarmFixtures.GiveItGround(world, farm, reach: 2);
            }

            if (bridge is null && world.MostEverAlive >= config.BridgeUnlockPopulation)
            {
                HashSet<GridPos> before = BridgeTests.Reached(world);
                bridge = BridgeTests.RaiseABridge(world, BridgeTests.ACrossing(world));
                Assert.True(world.Mark(BuildingKind.Well, BridgeTests.AcrossTheRiver(world, before, bridge)).Allowed);
            }

            if (barn.HerdHead > 0 && !world.Villagers.Any(v => v.Alive && v.CanWork && v.PinnedTrade == JobKind.Herdsman))
            {
                Villager hand = world.Villagers.Where(v => v.Alive && v.CanWork).OrderByDescending(v => v.Id).First();
                world.SetPinnedTrade(hand, JobKind.Herdsman);
            }
        }

        return (world, StateHash.Compute(world), Const(typeof(PhaseFiveGoldenTests), "PhaseFiveGoldenHash"), "per-tick");
    }

    // ⭐ THE CANDIDATE PHASE 6 POSE (`phase-6-golden.md` §5): Phase 5's pose, line for line, and on top of it the Phase 6 buildings
    // marked as a player marks them once each is learned — the school (its library gate skipped, as Phase 5 skipped the mill's)
    // once a child is of school age, the herbalist's hut at the first illness, the infirmary at the first outbreak. Arms:
    // ZZ_YEARS (30), ZZ_SEED (12345), ZZ_SCHOOL=child|0|none, ZZ_HUT=learned|none, ZZ_INF=learned|none.
    private static (SimWorld, ulong, ulong, string) PhaseSixPose(Seen seen)
    {
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "30");
        string school = Environment.GetEnvironmentVariable("ZZ_SCHOOL") ?? "child";
        string hut = Environment.GetEnvironmentVariable("ZZ_HUT") ?? "learned";
        string inf = Environment.GetEnvironmentVariable("ZZ_INF") ?? "learned";
        SimConfig config = ShippedConfig.Established();
        if (Environment.GetEnvironmentVariable("ZZ_SEED") is string seedText)
        {
            config = config with { Seed = ulong.Parse(seedText) };
        }

        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        SimWorld world = loop.World;
        Assert.True(world.Mark(BuildingKind.Farmhouse, FarmFixtures.ClearGroundNear(world)).Allowed);
        FoodChainTests.RaiseA(world, BuildingKind.Mill);
        FoodChainTests.RaiseA(world, BuildingKind.Bakery);
        Workplace quarry = QuarryTests.RaiseAQuarry(world, QuarryTests.TheNearestReachableRock(world));
        QuarryTests.GiveItRock(world, quarry, 6);
        Workplace mine = MineTests.RaiseAMine(world, MineTests.TheNearestReachable(world, Terrain.IronDeposit));
        MineTests.GiveItIron(world, mine, 6);
        ToolsTests.RaiseASmithy(world);
        ObstacleTests.RaiseAWellNearTheFounding(world);
        TradeTests.RaiseAPost(world);
        Workplace barn = HerdTests.RaiseABarn(world);
        HerdTests.GivePasture(world, barn, 20);
        world.TradeKeep.Set(Goods.Firewood, 100);
        world.TradeBuy.Set(Goods.Stone, 50);
        Assert.True(world.SetTradeBuyHead(4).Allowed);
        if (school != "none")
        {
            world.LearnTheSchool();
        }

        Workplace? farm = null;
        Bridge? bridge = null;
        bool schoolMarked = false, hutMarked = false, infMarked = false;
        bool far = Environment.GetEnvironmentVariable("ZZ_FAR") == "1";
        GridPos? farTile = null;
        Workplace? farFarm = null;
        for (int t = 0; t < years * config.TicksPerYear; t++)
        {
            loop.StepOnce();
            seen.Tick(world);
            if (farm is null && world.Workplaces.FirstOrDefault(w => w.Kind == JobKind.Farmer && !w.IsSite) is Workplace stood)
            {
                farm = stood;
                FarmFixtures.GiveItGround(world, farm, reach: 2);
            }

            if (bridge is null && world.MostEverAlive >= config.BridgeUnlockPopulation)
            {
                HashSet<GridPos> before = BridgeTests.Reached(world);
                bridge = BridgeTests.RaiseABridge(world, BridgeTests.ACrossing(world));
                Assert.True(world.Mark(BuildingKind.Well, BridgeTests.AcrossTheRiver(world, before, bridge)).Allowed);
            }

            if (barn.HerdHead > 0 && !world.Villagers.Any(v => v.Alive && v.CanWork && v.PinnedTrade == JobKind.Herdsman))
            {
                if (world.Villagers.Where(v => v.Alive && v.CanWork).OrderByDescending(v => v.Id).FirstOrDefault() is Villager hand)
                {
                    world.SetPinnedTrade(hand, JobKind.Herdsman);
                }
            }

            if (far && farm is not null && farTile is null)
            {
                farTile = DryGroundFor(world);
                Assert.True(world.Mark(BuildingKind.Farmhouse, farTile.Value).Allowed);
                Marked.Add($"farfarm@y{world.Clock.Year}");
            }

            if (farTile is GridPos ft && farFarm is null
                && world.Workplaces.FirstOrDefault(w => w.Kind == JobKind.Farmer && !w.IsSite && w.Tile == ft) is Workplace stoodFar)
            {
                farFarm = stoodFar;
                FarmFixtures.GiveItGround(world, farFarm, reach: 2);
                Marked.Add($"farground@y{world.Clock.Year}");
            }

            if (!schoolMarked && school != "none" && (school == "0"
                || world.Villagers.Any(v => v.Alive && v.AgeYears >= config.SchoolStartingAge && v.AgeYears < config.SchoolLeavingAge)))
            {
                schoolMarked = MarkNear(world, BuildingKind.School, "school");
                if (schoolMarked)
                {
                    Assert.True(world.SetJobLimit(JobKind.Teacher, 1).Allowed);
                }
            }

            if (!hutMarked && hut != "none" && world.IsUnlocked(BuildingKind.HerbalistsHut))
            {
                hutMarked = MarkNear(world, BuildingKind.HerbalistsHut, "hut");
            }

            if (!infMarked && inf == "hut" && hutMarked)
            {
                world.FirstOutbreakTick ??= world.Tick;
            }

            if (!infMarked && inf != "none" && world.IsUnlocked(BuildingKind.Infirmary))
            {
                infMarked = MarkNear(world, BuildingKind.Infirmary, "infirmary");
            }
        }

        return (world, StateHash.Compute(world), 0UL, $"per-tick years={years} seed={config.Seed} school={school}/{schoolMarked} hut={hut}/{hutMarked} inf={inf}/{infMarked}");
    }

    private static readonly List<string> Marked = new();

    // The nearest clear ground for a farmhouse whose whole reach-2 field lies outside every well's and the river's dry-year reach.
    private static GridPos DryGroundFor(SimWorld world)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 4; radius < 40; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var at = new GridPos(site.X + dx, site.Y + dy);
                    if (world.HasSomethingToHarvest(at) || !world.CanBuildAt(BuildingKind.Farmhouse, at).Allowed)
                    {
                        continue;
                    }

                    bool dry = true;
                    for (int fy = -4; fy <= 4 && dry; fy++)
                    {
                        for (int fx = -4; fx <= 4 && dry; fx++)
                        {
                            dry = !world.IsWatered(new GridPos(at.X + fx, at.Y + fy));
                        }
                    }

                    if (dry)
                    {
                        return at;
                    }
                }
            }
        }

        throw new InvalidOperationException("no dry ground");
    }

    private static bool MarkNear(SimWorld world, BuildingKind kind, string label)
    {
        GridPos site = world.Map.FoundingSite;
        for (int radius = 3; radius < 30; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    var tile = new GridPos(site.X + dx, site.Y + dy);
                    if (world.CanBuildAt(kind, tile).Allowed && world.Mark(kind, tile).Allowed)
                    {
                        Marked.Add($"{label}@y{world.Clock.Year}s{(int)world.Clock.Season}");
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static (SimWorld, ulong, ulong, string) Departure(Seen seen)
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink(), 9UL);
        Step(loop, config.TicksPerYear * 15, seen);
        return (loop.World, StateHash.Compute(loop.World), Const(typeof(ContentmentTests), "LeavingGolden"), "per-tick");
    }

    private static (SimWorld, ulong, ulong, string) RunDown(Seen seen)
    {
        SimConfig config = VillageFixtures.Village;
        SimLoop loop = SimFactory.CreatePhase0(config, new InMemoryLogSink());
        ColdStartTests.PlayTheOpening(loop.World);
        Step(loop, config.TicksPerYear * 6, seen);
        return (loop.World, StateHash.Compute(loop.World), Const(typeof(HealthTests), "RunDownGolden"), "per-tick");
    }

    // HerbalistTests.TheFeverGoldensVillage(true), line for line.
    private static (SimWorld, ulong, ulong, string) Fever(Seen seen)
    {
        SimLoop loop = SimFactory.CreatePhase0(VillageFixtures.Village with { FeverDays = 10 }, new InMemoryLogSink());
        SimWorld world = loop.World;
        Workplace hut = HerbalistTests.RaiseAHut(world);
        foreach (Villager v in world.Villagers.Where(x => x.Alive && x.WorkplaceId != hut.Id))
        {
            v.PlainSeasons = 12;
            v.PlainOn = FoodGroup.Forage;
        }

        Step(loop, world.Config.TicksPerYear * 2, seen);
        return (world, StateHash.Compute(world), Const(typeof(HerbalistTests), "FeverGoldenHash"), "per-tick");
    }

    // InfirmaryTests.TheBedsGoldensVillage(true), line for line; its two private helpers by reflection.
    private static (SimWorld, ulong, ulong, string) Beds(Seen seen)
    {
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load() with { Seed = 7 }, new InMemoryLogSink());
        SimWorld world = loop.World;
        (Workplace bed, Villager herbalist) = InfirmaryTests.RaiseAnInfirmary(world, remedies: 6);
        bed.Store.Add(Goods.Firewood, 20);
        Call(typeof(InfirmaryTests), "At", world, 7);
        world.FirstIllnessTick ??= 0UL;
        foreach (Villager v in world.Villagers.Where(v => v.Alive).Where(v => v.Id != herbalist.Id).Take(3))
        {
            world.GiveAFever(v);
        }

        Step(loop, world.Config.TicksPerDay * 20, seen);
        return (world, StateHash.Compute(world), Const(typeof(InfirmaryTests), "BedsGoldenHash"), "per-tick");
    }

    // HerbalistTests.TheFetchGoldensVillage(), line for line; its private helpers by reflection.
    private static (SimWorld, ulong, ulong, string) Fetch(Seen seen)
    {
        SimConfig config = (SimConfig)Prop(typeof(HerbalistTests), "LongFever");
        var kept = ((SimLoop, Workplace, Villager))Call(typeof(HerbalistTests), "Kept", 3, config)!;
        (SimLoop loop, _, Villager herbalist) = kept;
        SimWorld world = loop.World;
        Call(typeof(HerbalistTests), "BusyTheHerbalist", world, herbalist);
        var pair = ((Villager, Villager))Call(typeof(HerbalistTests), "APair", world, herbalist)!;
        world.GiveAFever(pair.Item1);
        Step(loop, world.Config.TicksPerDay * 16, seen);
        return (world, StateHash.Compute(world), Const(typeof(HerbalistTests), "FetchGoldenHash"), "per-tick");
    }

    private static (SimWorld, ulong, ulong, string) Tavern()
    {
        var run = ((SimWorld, int, int, int))Call(typeof(TavernTests), "ASettledValley", true)!;
        return (run.Item1, StateHash.Compute(run.Item1), Const(typeof(TavernTests), "TavernGolden"), "end-only");
    }

    private static (SimWorld, ulong, ulong, string) Burying()
    {
        object buried = Call(typeof(CemeteryTests), "ABuryingValley")!;
        var world = (SimWorld)buried.GetType().GetProperty("World")!.GetValue(buried)!;
        return (world, StateHash.Compute(world), Const(typeof(CemeteryTests), "BuryingGolden"), "end-only");
    }

    // ---------------------------------------------------------------- plumbing

    private static void Step(SimLoop loop, long ticks, Seen seen)
    {
        for (long t = 0; t < ticks; t++)
        {
            loop.StepOnce();
            seen.Tick(loop.World);
        }
    }

    private static SimConfig NoSkill(SimConfig config) => config with
    {
        MasterySpeedBonusPercent = 0,
        FoundingMasters = 0,
        FoundingJourneymen = 0,
        SeededRhythm = false,
    };

    private const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

    private static ulong Const(Type type, string name) => (ulong)type.GetField(name, Any)!.GetValue(null)!;

    private static object Prop(Type type, string name) => type.GetProperty(name, Any)!.GetValue(null)!;

    private static object? Call(Type type, string name, params object?[] args)
    {
        MethodInfo m = type.GetMethods(Any).Single(x => x.Name == name && x.GetParameters().Length == args.Length);
        return m.Invoke(null, args);
    }

    // ---------------------------------------------------------------- the counting

    private sealed class Seen
    {
        private bool _ticked;
        private long _pupilTicks, _teacherWorked, _infirmaryWorked, _unsettledDays, _plainDays, _bedTicks, _infirmaryBedTicks;
        private long _drawing, _toWater, _toWell, _toRiver, _atRiver, _dryDays, _foretoldDays, _blightDays, _carterDays, _comfortDays;
        private int _witheredMax, _blightedMax, _fireMarksMax, _wellsMax, _peak;
        private readonly HashSet<(int, int)> _fevers = new(), _tended = new(), _infPatients = new();
        private readonly SortedDictionary<int, int> _herdMax = new();
        private readonly SortedDictionary<Goods, int> _heldMax = new();
        private readonly List<string> _end = new();
        private static readonly Goods[] Watched = { Goods.Herbs, Goods.Remedy, Goods.Wool, Goods.WoolCoat, Goods.Ale, Goods.Barley, Goods.Wheat };

        private readonly SortedDictionary<string, string> _first = new();

        private void First(SimWorld world, string what, bool now)
        {
            if (now && !_first.ContainsKey(what))
            {
                _first[what] = $"y{world.Clock.Year}s{(int)world.Clock.Season}";
            }
        }

        internal void Tick(SimWorld world)
        {
            _ticked = true;
            First(world, "pupil", world.Villagers.Any(v => v.Alive && v.IsPupil));
            First(world, "unsettled", world.Villagers.Any(v => v.Alive && v.SeasonsUnsettled > 0));
            First(world, "left", world.Villagers.Any(v => v.LeftAtTick is not null && v.ContentmentCauses != 0));
            First(world, "plain", world.Villagers.Any(v => v.Alive && v.PlainSeasons > 0));
            First(world, "fever", world.Villagers.Any(v => v.Alive && v.FeverDay > 0));
            First(world, "tended", world.Villagers.Any(v => v.Alive && v.TendedBy != 0));
            First(world, "infbed", world.Villagers.Any(v => v.Alive && v.State == VillagerState.SickInBed && v.BedAt != 0 && world.FindWorkplace(v.BedAt) is Workplace ib && SimWorld.IsAnInfirmary(ib)));
            First(world, "remedy", world.Workplaces.Any(w => w.MadeEverOf(Goods.Remedy) > 0));
            First(world, "well", world.Villagers.Any(v => v.State == VillagerState.DrawingWater));
            First(world, "river", world.Villagers.Any(v => v.State == VillagerState.DrawingAtTheRiver));
            First(world, "dry", world.DryYearNow);
            First(world, "foretold", world.DryYearForetold);
            First(world, "withered", world.WitheredTiles.Count > 0);
            First(world, "blight", world.BlightedTiles.Count > 0);
            First(world, "fire", world.FireMarks.Count > 0);
            First(world, "carter", world.Carter is not null);
            bool day = world.Tick % (ulong)world.Config.TicksPerDay == 0;
            _peak = Math.Max(_peak, world.Villagers.Count(v => v.Alive));
            foreach (Villager v in world.Villagers)
            {
                if (!v.Alive)
                {
                    continue;
                }

                _pupilTicks += v.IsPupil ? 1 : 0;
                _bedTicks += v.State == VillagerState.SickInBed ? 1 : 0;
                if (v.State == VillagerState.SickInBed && v.BedAt != 0 && world.FindWorkplace(v.BedAt) is Workplace b && SimWorld.IsAnInfirmary(b))
                {
                    _infirmaryBedTicks++;
                    _infPatients.Add((v.Id, v.FeverYear));
                }
                _drawing += v.State == VillagerState.DrawingWater ? 1 : 0;
                _toWater += v.State == VillagerState.TravelingToWater ? 1 : 0;
                _toWell += v.State == VillagerState.WalkingToTheWell ? 1 : 0;
                _toRiver += v.State == VillagerState.WalkingToTheRiver ? 1 : 0;
                _atRiver += v.State == VillagerState.DrawingAtTheRiver ? 1 : 0;
                if (v.FeverDay > 0)
                {
                    _fevers.Add((v.Id, v.FeverYear));
                }

                if (v.TendedBy != 0)
                {
                    _tended.Add((v.Id, v.FeverYear));
                }

                if (day)
                {
                    _unsettledDays += v.SeasonsUnsettled > 0 ? 1 : 0;
                    _plainDays += v.PlainSeasons > 0 ? 1 : 0;
                    _comfortDays += v.ContentmentComforts != 0 ? 1 : 0;
                }
            }

            _teacherWorked += world.Workplaces.Any(w => w.Kind == JobKind.Teacher && !w.IsSite && w.WorkerIds.Count > 0) ? 1 : 0;
            _infirmaryWorked += world.Workplaces.Any(w => SimWorld.IsAnInfirmary(w) && !w.IsSite && w.WorkerIds.Count > 0) ? 1 : 0;
            _witheredMax = Math.Max(_witheredMax, world.WitheredTiles.Count);
            _blightedMax = Math.Max(_blightedMax, world.BlightedTiles.Count);
            _fireMarksMax = Math.Max(_fireMarksMax, world.FireMarks.Count);
            _wellsMax = Math.Max(_wellsMax, world.Wells.Count);
            if (!day)
            {
                return;
            }

            _dryDays += world.DryYearNow ? 1 : 0;
            _foretoldDays += world.DryYearForetold ? 1 : 0;
            _blightDays += world.BlightNow ? 1 : 0;
            _carterDays += world.Carter is not null ? 1 : 0;
            var herd = new Dictionary<int, int>();
            var held = new Dictionary<Goods, int>();
            foreach (Workplace w in world.Workplaces)
            {
                if (w.HerdHead > 0)
                {
                    int kind = w.HerdKind ?? -1;
                    herd[kind] = herd.GetValueOrDefault(kind) + w.HerdHead;
                }

                Add(held, w.Store);
            }

            foreach (StoreBuilding s in world.StoreBuildings)
            {
                Add(held, s.Store);
            }

            foreach (Household h in world.Households)
            {
                Add(held, h.Stockpile);
            }

            foreach (var (k, n) in herd)
            {
                _herdMax[k] = Math.Max(_herdMax.GetValueOrDefault(k), n);
            }

            foreach (var (g, n) in held)
            {
                _heldMax[g] = Math.Max(_heldMax.GetValueOrDefault(g), n);
            }
        }

        private static void Add(Dictionary<Goods, int> held, Stockpile store)
        {
            foreach (Goods g in Watched)
            {
                if (store[g] > 0)
                {
                    held[g] = held.GetValueOrDefault(g) + store[g];
                }
            }
        }

        internal void End(SimWorld world)
        {
            int Made(Goods g) => world.Workplaces.Sum(w => w.MadeEverOf(g));
            int Moments(string title) => world.Moments.Count(m => m.Title == title);
            int Standing(JobKind k) => world.Workplaces.Count(w => w.Kind == k && !w.IsSite);
            int Hard(HardYearKind k) => world.HardYears.Count(h => h.Kind == k);

            _end.Add($"school: teachers={Standing(JobKind.Teacher)} schooled={world.Villagers.Count(v => v.SchoolTicks > 0)} "
                + $"whole-term={world.Villagers.Count(v => v.SchoolTicks >= world.Config.SchoolTermTicks)} "
                + $"school-ticks={world.Villagers.Sum(v => (long)v.SchoolTicks)}");
            _end.Add($"contentment: left={world.Villagers.Count(v => v.LeftAtTick is not null)} "
                + $"left-unsettled={world.Villagers.Count(v => v.LeftAtTick is not null && v.ContentmentCauses != 0)} "
                + $"unsettled-now={world.Villagers.Count(v => v.Alive && v.SeasonsUnsettled > 0)} taverns={Standing(JobKind.TavernKeeper)}");
            _end.Add($"diet+health: plain-now={world.Villagers.Count(v => v.Alive && v.PlainSeasons > 0)} plain-moments={Moments("A plain diet")} "
                + $"rundown-moments={Moments("Run down")} sickdays-now={world.Villagers.Where(v => v.Alive).Sum(v => v.SickDays)}");
            _end.Add($"fever: ever-fevered={world.Villagers.Count(v => v.FeverYear > 0)} died={world.Villagers.Count(v => v.CauseOfDeath == CauseOfDeath.Fever)} "
                + $"winter-moments={Moments("Fever comes with the winter")} herbalists={Standing(JobKind.Herbalist)} "
                + $"infirmaries={world.Workplaces.Count(w => w.RaisedAs == BuildingKind.Infirmary && !w.IsSite)} "
                + $"herbs-made={Made(Goods.Herbs)} remedies-made={Made(Goods.Remedy)} first-illness={world.FirstIllnessTick?.ToString() ?? "-"}");
            _end.Add($"water: per-head={world.Config.WaterPerPersonPerDay} wells-now={world.Wells.Count}");
            _end.Add($"hard years: dry={Hard(HardYearKind.Dry)} blight={Hard(HardYearKind.Blight)} fire={Hard(HardYearKind.Fire)} "
                + $"harvests-ripened={world.HarvestsRipened} next-dry={world.NextDryYear} next-blight={world.NextBlightYear} fire-moments={Moments("Fire")} dry-coming={Moments("A dry year coming")} dry-thaw={Moments("A dry year")}");
            _end.Add($"wool: wool-made={Made(Goods.Wool)} coats-made={Made(Goods.WoolCoat)} ale-made={Made(Goods.Ale)}");
            _end.Add($"carter: record={world.CarterRecord.Count} calls-heard={world.CarterCallsHeard} calls-spent={world.CarterCallsSpent}");
            _end.Add($"gifts: monuments={world.Monuments.Count} fountain-ticks={world.FountainTicks} fountain-learned={world.FountainLearned} "
                + $"rock-ticks={world.ShiningRockTicks} rock-found={world.ShiningRockFound}");
            _end.Add($"people: alive={world.Villagers.Count(v => v.Alive)} ever={world.Villagers.Count} bands={world.BandsEverKnocked}");
        }

        internal IEnumerable<string> Lines()
        {
            if (_ticked)
            {
                yield return $"tick: pupil-ticks={_pupilTicks} teacher-worked-ticks={_teacherWorked} unsettled-days={_unsettledDays} "
                    + $"comfort-days={_comfortDays} plain-days={_plainDays} bed-ticks={_bedTicks} infirmary-bed-ticks={_infirmaryBedTicks} infirmary-worked-ticks={_infirmaryWorked} "
                    + $"fevers={_fevers.Count} tended={_tended.Count} infirmary-patients={_infPatients.Count}";
                yield return $"tick: drawing={_drawing} to-water={_toWater} to-well={_toWell} to-river={_toRiver} at-river={_atRiver} wells-max={_wellsMax} dry-days={_dryDays} "
                    + $"foretold-days={_foretoldDays} withered-max={_witheredMax} blight-days={_blightDays} blighted-max={_blightedMax} "
                    + $"fire-marks-max={_fireMarksMax} carter-days={_carterDays} peak={_peak}";
                yield return $"first: {string.Join(" ", _first.Select(kv => $"{kv.Key}={kv.Value}"))}";
                yield return $"tick: herd-max {string.Join(" ", _herdMax.Select(kv => $"kind{kv.Key}={kv.Value}"))} "
                    + $"held-max {string.Join(" ", _heldMax.Select(kv => $"{kv.Key}={kv.Value}"))}";
            }

            foreach (string line in _end)
            {
                yield return line;
            }
        }
    }
}

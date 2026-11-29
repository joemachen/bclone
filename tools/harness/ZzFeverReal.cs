using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D958's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). `specs/health.md §6.8`: W6 piece 2 with the real code, three arms —
//   off    — fever_days 0: the village as piece 1 left it;
//   bare   — fever on, nobody builds a hut (as the unattended harness never does);
//   kept   — fever on, a herbalist's hut raised at load beside the home with the least walk to the others, a hand pinned to it, the
//            village told it knows herbalism (the hut is learned at the first illness; a save from before has none recorded).
// One ZZR line a run: alive at the start and the end, deaths by cause (fever its own), fevers, those tended, remedies made,
// herbs gathered, the herbalist's walk to the furthest home, people in a village (the size the under-50 claim is about).
//
//   OnSaves   — ZZ_SAVES (COPIES of Joe's saves, the newest in each folder), ZZ_YEARS (5); lived-in only (Year 2+, 5 people+).
//   OnPlayed  — the played opening, forage alone (ZZ_PLAYED=1), seeds ZZ_SEEDS (1–24), ZZ_YEARS (30), a granary and a
//               warehouse at Year 3.
// ZZ_ARM = off | bare | kept. ZZ_PIN=0: the herbalist hired by the village, not pinned. ZZ_CRISIS=n: fever's danger from day n
// (D960's gentler fever). ZZ_TRACE=1: a ZZT line a run — what the herbalist was doing on each tick someone lay fevered and
// untended (D960: on the way 31%, back to the hut for the next remedy 17%, not hired 14%).
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzFeverReal --logger "console;verbosity=detailed"`; delete.
public sealed class ZzFeverReal
{
    private readonly ITestOutputHelper _o;

    public ZzFeverReal(ITestOutputHelper o) => _o = o;

    private static string ArmName => Environment.GetEnvironmentVariable("ZZ_ARM") ?? "kept";

    private static SimConfig Arm(SimConfig c)
    {
        SimConfig a = ArmName == "off" ? c with { FeverDays = 0 } : c;
        return Environment.GetEnvironmentVariable("ZZ_CRISIS") is string crisis ? a with { FeverCrisisDay = int.Parse(crisis) } : a;
    }

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder)
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "5");
        string file = Directory.GetFiles(Path.Combine(root, folder), "*.save").OrderByDescending(File.GetLastWriteTimeUtc).First();
        SaveOpened opened = SaveFile.Open(file, Arm(ShippedConfig.Load()));
        if (opened.Loop is null) { return; }
        if (opened.Loop.World.Clock.Year < 2 || opened.Loop.World.Population < 5) { return; }
        Measure(folder, opened.Loop, years, markAt: 0);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnPlayed(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_PLAYED") != "1") { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "30");
        SimLoop loop = SimFactory.CreatePhase0(Arm(ShippedConfig.Load()) with { Seed = (ulong)seed }, new Kith.Sim.Logging.InMemoryLogSink());
        ColdStartTests.PlayTheOpening(loop.World);
        Measure($"played{seed}", loop, years, markAt: 3);
    }

    private void Measure(string label, SimLoop loop, int years, int markAt)
    {
        SimWorld world = loop.World;
        SimConfig config = world.Config;
        int y0 = world.Clock.Year, alive0 = world.Population;
        var dead0 = world.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();
        Workplace? hut = null;
        string where = "-";
        int furthest = 0;
        bool raised = false;

        int fevers = 0, tended = 0, made = 0, gathered = 0, peakPeople = alive0;
        var seenFever = new HashSet<(int, int)>();
        var seenTended = new HashSet<(int, int)>();
        int lastRemedy = 0, lastHerbs = 0;
        var trace = new SortedDictionary<string, int>(StringComparer.Ordinal);
        bool tracing = Environment.GetEnvironmentVariable("ZZ_TRACE") == "1";
        for (int t = 0; t < config.TicksPerYear * years; t++)
        {
            if (markAt > 0 && t == config.TicksPerYear * markAt)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            // the hut, at load for a save, at Year 2 for a played valley (before its first run-down winter)
            if (ArmName == "kept" && !raised && t == (markAt > 0 ? config.TicksPerYear * 2 : 0))
            {
                raised = true;
                (hut, where, furthest) = RaiseAHutAmongTheHomes(world);
            }

            loop.StepOnce();
            foreach (Villager v in world.Villagers)
            {
                if (v.FeverDay > 0 && seenFever.Add((v.Id, v.FeverYear))) { fevers++; }
                if (v.TendedBy != 0 && seenTended.Add((v.Id, v.FeverYear))) { tended++; }
            }

            if (hut is not null)
            {
                made += Math.Max(0, hut.Store[Goods.Remedy] - lastRemedy);
                gathered += Math.Max(0, hut.Store[Goods.Herbs] - lastHerbs);
                (lastRemedy, lastHerbs) = (hut.Store[Goods.Remedy], hut.Store[Goods.Herbs]);
            }

            peakPeople = Math.Max(peakPeople, world.Population);
            if (tracing && hut is not null && world.Villagers.Any(v => v.Alive && v.FeverDay > 0 && v.TendedBy == 0))
            {
                string why = WhyUntended(world, hut);
                trace[why] = trace.GetValueOrDefault(why) + 1;
            }
        }

        if (tracing)
        {
            _o.WriteLine($"ZZT {label} " + string.Join(" ", trace.Select(kv => $"{kv.Key}={kv.Value}")));
        }

        var died = world.Villagers.Where(v => !v.Alive && !dead0.Contains(v.Id) && v.State != VillagerState.Left).ToList();
        _o.WriteLine($"ZZR {ArmName} {label} Y{y0}+{years} alive {alive0}->{world.Population} peak {peakPeople} "
            + $"old {died.Count(v => v.CauseOfDeath == CauseOfDeath.OldAge)} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} "
            + $"cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} fever {died.Count(v => v.CauseOfDeath == CauseOfDeath.Fever)} "
            + $"fevers {fevers} tended {tended} made {made} gathered {gathered} hut {where} furthest {furthest}");
    }

    /// <summary>
    /// The hut where a player would put it (D959): of the buildable tiles within 12 tiles' walk of the homes' medoid, one whose ring
    /// has woods — the most herbs a gather first, then the least walk to the medoid; a hand pinned to it, herbalism known.
    /// </summary>
    private static (Workplace? Hut, string Where, int Furthest) RaiseAHutAmongTheHomes(SimWorld world)
    {
        world.FirstIllnessTick ??= world.Tick;
        var homes = world.Households.Where(h => h.HomeTile is not null && world.LivingMembersOf(h) > 0).Select(h => h.HomeTile!.Value).Distinct().ToList();
        if (homes.Count == 0) { return (null, "nohomes", 0); }
        GridPos centre = homes.OrderBy(a => homes.Sum(b => (long)Math.Min(world.TravelCost.TicksBetween(a, b), 400))).First();
        var candidates = new List<(int Herbs, int Walk, GridPos At)>();
        for (int dy = -12; dy <= 12; dy++)
        {
            for (int dx = -12; dx <= 12; dx++)
            {
                var tile = new GridPos(centre.X + dx, centre.Y + dy);
                if (!world.Map.Contains(tile) || !world.CanBuildAt(BuildingKind.HerbalistsHut, tile).Allowed) { continue; }
                int walk = world.TravelCost.TicksBetween(tile, centre);
                if (walk > 12) { continue; }
                int herbs = HerbsAround(world, tile);
                candidates.Add((herbs, walk, tile));
            }
        }

        foreach ((int herbs, int walk, GridPos tile) in candidates.OrderByDescending(c => c.Herbs).ThenBy(c => c.Walk).ThenBy(c => c.At.Y).ThenBy(c => c.At.X))
        {
            if (!world.Mark(BuildingKind.HerbalistsHut, tile).Allowed) { continue; }
            Workplace plan = world.Workplaces.Last(w => w.Construction?.Kind == BuildingKind.HerbalistsHut);
            BuildFixtures.StockTheSite(plan);
            for (int i = 0; i <= plan.Construction!.Recipe.WorkTicks; i++) { plan.Construction.Work(); }
            GridPos stood = plan.Tile;
            world.Complete(plan);
            Workplace hut = world.Workplaces.Single(w => !w.IsSite && w.Tile == stood && w.Kind == JobKind.Herbalist);
            Villager? hand = world.Villagers.Where(v => v.Alive && v.CanTakeAJob)
                .OrderBy(v => world.TravelCost.TicksBetween(hut.Tile, world.RestingPoint(v).ToTile())).FirstOrDefault();
            // ZZ_PIN=0: no hand pinned — the village hires its herbalist as the game does, after the food floor (D959).
            if (hand is not null && Environment.GetEnvironmentVariable("ZZ_PIN") != "0")
            {
                foreach (Workplace other in world.Workplaces) { other.WorkerIds.Remove(hand.Id); }
                hut.WorkerIds.Add(hand.Id);
                hand.WorkplaceId = hut.Id;
                hand.PinnedTrade = JobKind.Herbalist;
            }

            int furthest = homes.Max(h => Math.Min(world.TravelCost.TicksBetween(hut.Tile, h), 999));
            return (hut, $"{stood.X},{stood.Y}/h{world.HerbsAGatherAt(hut)}", furthest);
        }

        return (null, "nowhere", 0);
    }

    /// <summary>ZZ_TRACE: what the hut's herbalist is doing on a tick someone lies fevered and untended.</summary>
    private static string WhyUntended(SimWorld world, Workplace hut)
    {
        Villager? h = world.Villagers.FirstOrDefault(v => v.Alive && v.WorkplaceId == hut.Id);
        if (h is null) { return "nobody-hired"; }
        if (h.FeverDay > 0 || h.State == VillagerState.SickInBed) { return "herbalist-ill"; }
        if (hut.Store[Goods.Remedy] == 0 && h.Carried[Goods.Remedy] == 0) { return "no-remedy:" + h.State; }
        if (h.TendingWhom != 0) { return "going:" + h.State; }
        return "else:" + h.State + ":" + world.Clock.Season;
    }

    /// <summary>Forest tiles within the forager's ring of <paramref name="at"/> — the cheap question asked of every candidate.</summary>
    private static int HerbsAround(SimWorld world, GridPos at)
    {
        int r = world.Config.GathererHutRingTiles, n = 0;
        for (int dy = -r; dy <= r; dy++)
        {
            for (int dx = -(r - Math.Abs(dy)); dx <= r - Math.Abs(dy); dx++)
            {
                var t = new GridPos(at.X + dx, at.Y + dy);
                if (world.Map.Contains(t) && world.Map.TerrainAt(t) == Terrain.Forest) { n++; }
            }
        }

        return n;
    }

    public static IEnumerable<object[]> Saves()
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return new[] { new object[] { "none" } }; }
        return Directory.GetDirectories(root).Select(d => new object[] { Path.GetFileName(d) });
    }

    public static IEnumerable<object[]> Seeds()
    {
        IEnumerable<int> seeds = Enumerable.Range(1, 24);
        if (Environment.GetEnvironmentVariable("ZZ_SEEDS") is string listed)
        {
            seeds = listed.Split(',').Select(int.Parse);
        }

        return seeds.Select(s => new object[] { s });
    }
}

using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D981's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). `specs/health.md §7` (W6 piece 3, the infirmary): what fever does with piece 2 as built, and the two things an
// infirmary could do that the herbalist cannot — so the spec is written against measured outbreaks, not a guess. Arms (ZZ_ARM):
//   bare    — fever on, nobody builds a hut (the untended village);
//   kept    — piece 2 as played: a herbalist's hut raised among the homes (ZzFeverReal's placement), its keeper hired by the
//             village as the game does (ZZ_PIN=1 pins one instead);
//   noroof  — kept, and fever no longer passes under a roof (both pass chances 0): the ceiling of "fever stops passing round a home";
//   ward    — noroof, and every fevered patient tended from their second day off the hut's shelf (one remedy each, while there is
//             one): the ceiling of "the sick are carried to the beds and the healer is already there";
//   bed     — ward, but tended only once they lie in bed (SickInBed): an infirmary among the homes, its walk as long as the walk home.
// ⭐ And the real code (D984, `health.md §7.7` step 6):
//   both    — kept, and an infirmary raised among the homes too (as a player who builds both would have it): two herbalists hired;
//   inf     — an infirmary alone, no hut (the village that builds it instead): one herbalist.
// One ZZI line a run: alive at the start and the end, peak people, deaths by cause; the outbreaks — winters, winters whose most
// fevered at once reached 2 / 3 / 4 / 6, the most at once, the most in one home at once; cases, cases caught at home (a housemate
// fevered the day before), fever deaths and how many of them were caught at home; tended; the ward's misses (empty shelf); and the
// first winter (years from the start) in which 2 / 3 / 4 lay fevered at once — the unlock's candidate thresholds.
//
//   OnSaves   — ZZ_SAVES (COPIES of Joe's saves, the newest in each folder), ZZ_YEARS (5); lived-in only (Year 2+, 5 people+).
//   OnPlayed  — the played opening, forage alone (ZZ_PLAYED=1), seeds ZZ_SEEDS (1–24), ZZ_YEARS (30), a granary and a
//               warehouse at Year 3, the hut at Year 2 (as ZzFeverReal).
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzInfirmary --logger "console;verbosity=detailed"`; delete.
public sealed class ZzInfirmary
{
    private readonly ITestOutputHelper _o;

    public ZzInfirmary(ITestOutputHelper o) => _o = o;

    private static string ArmName => Environment.GetEnvironmentVariable("ZZ_ARM") ?? "kept";

    private static bool Hut => ArmName is not ("bare" or "inf");

    private static bool Infirmary => ArmName is "both" or "inf";

    private static SimConfig Arm(SimConfig c) =>
        ArmName is "noroof" or "ward" or "bed" ? c with { FeverPassWeakOneIn = 0, FeverPassWellOneIn = 0 } : c;

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder)
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "5");
        string[] files = Directory.GetFiles(Path.Combine(root, folder), "*.save");
        if (files.Length == 0) { return; }
        string file = files.OrderByDescending(File.GetLastWriteTimeUtc).First();
        SaveOpened opened;
        try { opened = SaveFile.Open(file, Arm(ShippedConfig.Load())); }
        catch (Exception e) { _o.WriteLine($"ZZX {folder} {e.GetType().Name}"); return; }
        if (opened.Loop is null) { _o.WriteLine($"ZZX {folder} refused"); return; }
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
        int y0 = world.Clock.Year, alive0 = world.Population, peakPeople = alive0;
        var dead0 = world.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();
        Workplace? hut = null, infirmary = null;
        bool raised = false;
        int bedsMost = 0, inBedDays = 0;

        var seen = new HashSet<(int, int)>();
        var caughtAtHome = new HashSet<int>();     // villager ids whose latest case was caught at home
        var seenTended = new HashSet<(int, int)>();
        var winterPeak = new SortedDictionary<int, int>();
        int maxAtOnce = 0, maxInAHome = 0, cases = 0, atHome = 0, tended = 0, wardShort = 0;
        var firstAt = new int[] { -1, -1, -1, -1, -1 };   // index n: first winter (years from the start) n lay fevered at once
        var feveredHomesYesterday = new HashSet<int>();

        for (int t = 0; t < config.TicksPerYear * years; t++)
        {
            if (markAt > 0 && t == config.TicksPerYear * markAt)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            if (!raised && t == (markAt > 0 ? config.TicksPerYear * 2 : 0))
            {
                raised = true;
                if (Hut) { hut = RaiseAHutAmongTheHomes(world, BuildingKind.HerbalistsHut); }
                if (Infirmary)
                {
                    world.FirstOutbreakTick ??= world.Tick;
                    infirmary = RaiseAHutAmongTheHomes(world, BuildingKind.Infirmary);
                    hut ??= infirmary;
                }
            }

            loop.StepOnce();
            bool dayTurn = world.Tick % (ulong)config.TicksPerDay == 0UL;

            // the ward's ceiling: a patient carried in on their first day is tended from their second, off the hut's shelf
            if (ArmName is "ward" or "bed" && dayTurn && hut is not null)
            {
                foreach (Villager v in world.Villagers)
                {
                    if (!v.Alive || v.FeverDay < 2 || v.TendedBy != 0 || (ArmName == "bed" && v.State != VillagerState.SickInBed)) { continue; }
                    if (!hut.Store.TryTake(Goods.Remedy, 1)) { wardShort++; continue; }
                    v.TendedBy = v.Id;
                    int halved = Math.Max(0, config.FeverDays - v.FeverDay) * world.TendedDaysLeftPercent() / 100;
                    v.FeverDay = config.FeverDays - halved;
                    if (v.State == VillagerState.SickInBed)
                    {
                        v.ActionTicksRemaining = Math.Min(v.ActionTicksRemaining, (halved + 1) * config.TicksPerDay);
                    }
                }
            }

            int atOnce = 0;
            var byHome = new Dictionary<int, int>();
            foreach (Villager v in world.Villagers)
            {
                if (!v.Alive || v.FeverDay == 0) { continue; }
                atOnce++;
                byHome[v.HouseholdId] = byHome.GetValueOrDefault(v.HouseholdId) + 1;
                if (seen.Add((v.Id, v.FeverYear)))
                {
                    cases++;
                    if (feveredHomesYesterday.Contains(v.HouseholdId)) { atHome++; caughtAtHome.Add(v.Id); }
                    else { caughtAtHome.Remove(v.Id); }
                }

                if (v.TendedBy != 0 && seenTended.Add((v.Id, v.FeverYear))) { tended++; }
            }

            if (dayTurn)
            {
                // a home that already had a fever before today's new cases were drawn
                feveredHomesYesterday = byHome.Where(kv => kv.Value > 0).Select(kv => kv.Key).ToHashSet();
            }

            if (atOnce > 0)
            {
                int y = world.Clock.Year - y0;
                winterPeak[y] = Math.Max(winterPeak.GetValueOrDefault(y), atOnce);
                maxAtOnce = Math.Max(maxAtOnce, atOnce);
                maxInAHome = Math.Max(maxInAHome, byHome.Values.Max());
                for (int n = 2; n <= 4; n++) { if (atOnce >= n && firstAt[n] < 0) { firstAt[n] = y; } }
            }

            peakPeople = Math.Max(peakPeople, world.Population);
            if (infirmary is not null)
            {
                int beds = world.BedsTakenAt(infirmary);
                bedsMost = Math.Max(bedsMost, beds);
                if (dayTurn) { inBedDays += beds; }
            }
        }

        var died = world.Villagers.Where(v => !v.Alive && !dead0.Contains(v.Id) && v.State != VillagerState.Left).ToList();
        var fever = died.Where(v => v.CauseOfDeath == CauseOfDeath.Fever).ToList();
        int W(int n) => winterPeak.Values.Count(p => p >= n);
        _o.WriteLine($"ZZI {ArmName} {label} Y{y0}+{years} alive {alive0}->{world.Population} peak {peakPeople} "
            + $"old {died.Count(v => v.CauseOfDeath == CauseOfDeath.OldAge)} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} "
            + $"cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} fever {fever.Count} feverhome {fever.Count(v => caughtAtHome.Contains(v.Id))} "
            + $"winters {winterPeak.Count} w2 {W(2)} w3 {W(3)} w4 {W(4)} w6 {W(6)} most {maxAtOnce} mosthome {maxInAHome} "
            + $"cases {cases} athome {atHome} tended {tended} wardshort {wardShort} first2 {firstAt[2]} first3 {firstAt[3]} first4 {firstAt[4]} "
            + $"inf {(infirmary is null ? "-" : "yes")} bedsmost {bedsMost} beddays {inBedDays} hired {world.Workplaces.Where(w => w.Kind == JobKind.Herbalist).Sum(w => w.WorkerIds.Count)}");
    }

    /// <summary>The placement below, for ZzUnlocks (D986).</summary>
    internal static Workplace? RaiseAHutAmongTheHomesFor(SimWorld world, BuildingKind kind) => RaiseAHutAmongTheHomes(world, kind);

    /// <summary>ZzFeverReal's placement (D959): the woodiest buildable tile within 12 tiles' walk of the homes' medoid.</summary>
    private static Workplace? RaiseAHutAmongTheHomes(SimWorld world, BuildingKind kind)
    {
        world.FirstIllnessTick ??= world.Tick;
        var homes = world.Households.Where(h => h.HomeTile is not null && world.LivingMembersOf(h) > 0).Select(h => h.HomeTile!.Value).Distinct().ToList();
        if (homes.Count == 0) { return null; }
        GridPos centre = homes.OrderBy(a => homes.Sum(b => (long)Math.Min(world.TravelCost.TicksBetween(a, b), 400))).First();
        var candidates = new List<(int Herbs, int Walk, GridPos At)>();
        for (int dy = -12; dy <= 12; dy++)
        {
            for (int dx = -12; dx <= 12; dx++)
            {
                var tile = new GridPos(centre.X + dx, centre.Y + dy);
                if (!world.Map.Contains(tile) || !world.CanBuildAt(kind, tile).Allowed) { continue; }
                int walk = world.TravelCost.TicksBetween(tile, centre);
                if (walk > 12) { continue; }
                candidates.Add((HerbsAround(world, tile), walk, tile));
            }
        }

        // D987: the infirmary needs no woods since the split — the least walk to the homes first; a hut the woodiest.
        var ordered = kind == BuildingKind.Infirmary
            ? candidates.OrderBy(c => c.Walk).ThenBy(c => c.At.Y).ThenBy(c => c.At.X)
            : candidates.OrderByDescending(c => c.Herbs).ThenBy(c => c.Walk).ThenBy(c => c.At.Y).ThenBy(c => c.At.X);
        foreach ((int _, int _, GridPos tile) in ordered)
        {
            if (!world.Mark(kind, tile).Allowed) { continue; }
            Workplace plan = world.Workplaces.Last(w => w.Construction?.Kind == kind);
            BuildFixtures.StockTheSite(plan);
            for (int i = 0; i <= plan.Construction!.Recipe.WorkTicks; i++) { plan.Construction.Work(); }
            GridPos stood = plan.Tile;
            world.Complete(plan);
            Workplace hut = world.Workplaces.Single(w => !w.IsSite && w.Tile == stood && w.Kind == JobKind.Herbalist && world.BuildingKindOf(w) == kind);
            if (Environment.GetEnvironmentVariable("ZZ_PIN") == "1")
            {
                Villager? hand = world.Villagers.Where(v => v.Alive && v.CanTakeAJob)
                    .OrderBy(v => world.TravelCost.TicksBetween(hut.Tile, world.RestingPoint(v).ToTile())).FirstOrDefault();
                if (hand is not null)
                {
                    foreach (Workplace other in world.Workplaces) { other.WorkerIds.Remove(hand.Id); }
                    hut.WorkerIds.Add(hand.Id);
                    hand.WorkplaceId = hut.Id;
                    hand.PinnedTrade = JobKind.Herbalist;
                }
            }

            return hut;
        }

        return null;
    }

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

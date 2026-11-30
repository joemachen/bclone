using System.Reflection;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D989's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ (with ZzInfirmary.cs, for its hut
// placement) to run and DELETED from there before any commit (D420). Joe (2026-11-29): "with the intro of health/fevers/flu/herbalist,
// it feels a little too difficult and complex at the beginning" — "okay spec and measure founders remedies plus fever from outside".
//
// ZZ_GATE — when fever may first come to the village (before it, the world runs with fever off; at it, the shipped fever is swapped
// in by reflection — a measurement trick, never the game's way):
//   none     — as built: from the founding;
//   popN     — once the village has held N people;
//   nomads   — once the first band of nomads has come (BandsEverKnocked);
//   eitherN  — whichever of the two first.
// ZZ_CHEST — K remedies in the founders' cart (0: no chest and no healer — piece 2 as built). With a chest, one founder knows herbs
//   from the founding: each day she sits with one fevered, untended villager (the weak first, then the longest fevered) once the
//   walk from the cart to their home is walked since their fever began, a remedy from the chest each (tended as a herbalist's visit
//   tends); she doses her own fever too. Herbs are known from the founding (`FirstIllnessTick` 0), so the grace year is long past.
//   When the chest holds ZZ_LOW (2) or fewer, the hut is learned (the chest's moment) and raised a season later among the homes,
//   its herbalist hired by the village; from then the founder stops (the hut's herbalist and the fetch take over).
//
// One ZZO line a run (years from the founding, one decimal; -1 never): fever opens · its first case · the first outbreak (3 at once) ·
// the chest runs low (the hut's moment) · fever dead in the first three fever winters and in all · cases in each of the first four
// fever winters · people when fever opened · chest left at the end · tended by the founder · the infirmary's moment counted two years
// from the hut's (infhut) or from the first fever (inffever).
//
//   OnPlayed — forage only (the hungry case); OnEvery — a lodge, a fishery and a farm raised free (the well-fed case). ZZ_YEARS (30).
//   OnSaves  — his saves (ZZ_SAVES, COPIES, the newest of each folder): what each already has — people, bands ever, boats ever,
//              the first illness — so the gates can be read against villages he has played (no stepping).
public sealed class ZzOutside
{
    private readonly ITestOutputHelper _o;

    public ZzOutside(ITestOutputHelper o) => _o = o;

    private static readonly FieldInfo ConfigField =
        typeof(SimWorld).GetField("<Config>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("SimWorld.Config has no backing field to swap");

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnPlayed(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_PLAYED") != "1") { return; }
        Run($"played{seed}", seed, varied: false);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnEvery(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_EVERY") != "1") { return; }
        Run($"every{seed}", seed, varied: true);
    }

    [Theory]
    [MemberData(nameof(Folders))]
    public void OnSaves(string folder)
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return; }
        string[] files = Directory.GetFiles(Path.Combine(root, folder), "*.save");
        if (files.Length == 0) { return; }
        SaveOpened opened;
        try { opened = SaveFile.Open(files.OrderByDescending(File.GetLastWriteTimeUtc).First(), ShippedConfig.Load()); }
        catch (Exception) { return; }
        if (opened.Loop is null) { return; }
        SimWorld w = opened.Loop.World;
        if (w.Clock.Year < 2 || w.Population < 5) { return; }
        int peak = w.Villagers.Count(v => v.Alive) + w.Villagers.Count(v => !v.Alive && v.State != VillagerState.Left);
        _o.WriteLine($"ZZV {folder} Y{w.Clock.Year} pop {w.Population} everlived {w.Villagers.Count} bands {w.BandsEverKnocked} boats {w.BoatsEverCame} "
            + $"ill {(w.FirstIllnessTick is ulong i ? $"{(double)i / w.Config.TicksPerYear:0.0}" : "-")} hall {(w.TownHall is null ? 0 : 1)}");
    }

    private void Run(string label, int seed, bool varied)
    {
        SimConfig shipped = ShippedConfig.Load() with { Seed = (ulong)seed };
        string gate = Environment.GetEnvironmentVariable("ZZ_GATE") ?? "none";
        int chest = int.Parse(Environment.GetEnvironmentVariable("ZZ_CHEST") ?? "0");
        int low = int.Parse(Environment.GetEnvironmentVariable("ZZ_LOW") ?? "2");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "30");
        bool open = gate == "none";
        SimLoop loop = SimFactory.CreatePhase0(open ? shipped : shipped with { FeverDays = 0 }, new Kith.Sim.Logging.InMemoryLogSink());
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        if (varied)
        {
            HuntingTests.RaiseALodgeFor(world);
            FishingTests.RaiseAFishery(world);
            Workplace farm = FarmFixtures.RaiseAFarm(world);
            FarmFixtures.GiveItGround(world, farm, 3);
        }

        int perYear = shipped.TicksPerYear, perDay = shipped.TicksPerDay;
        Villager? healer = chest > 0 ? world.Villagers.Where(v => v.Alive && v.CanWork).OrderBy(v => v.Id).FirstOrDefault() : null;
        if (chest > 0) { world.FirstIllnessTick = 0; }
        int left = chest, byHealer = 0;
        ulong? openAt = open ? 0UL : null, lowAt = null, hutDue = null;
        int popAtOpen = open ? world.Population : 0;
        bool hutUp = false;
        var seen = new HashSet<(int, int)>();
        var onset = new Dictionary<int, ulong>();
        var casesByWinter = new SortedDictionary<int, int>();
        var deadByWinter = new SortedDictionary<int, int>();
        ulong? firstCase = null, outbreak = null, infAt = null, infFever = null;
        var dead0 = world.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();
        var counted = new HashSet<int>();

        for (int t = 0; t < perYear * years; t++)
        {
            if (t == perYear * 3)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            // ZZ_GATE: fever let in
            if (!open && Gate(gate, world))
            {
                open = true;
                openAt = world.Tick;
                popAtOpen = world.Population;
                ConfigField.SetValue(world, shipped with { Seed = world.Config.Seed });
                if (chest == 0) { world.FirstIllnessTick = null; }
            }

            // the healer: whoever is alive and grown when fever comes (D989: an unattended opening loses a founder to its first
            // winter, and the healer it had picked with them — a harness artifact, not the design)
            if (chest > 0 && open && healer is not { Alive: true })
            {
                healer = world.Villagers.Where(v => v.Alive && v.CanWork).OrderBy(v => v.Id).FirstOrDefault();
            }

            // the chest's moment: the hut learned, and raised a season later (the player's answer)
            if (chest > 0 && lowAt is null && left <= low && openAt is not null)
            {
                lowAt = world.Tick;
                hutDue = world.Tick + (ulong)(perDay * shipped.DaysPerSeason);
            }

            if (!hutUp && hutDue is ulong due && world.Tick >= due)
            {
                hutUp = true;
                Workplace? hut = ZzInfirmary.RaiseAHutAmongTheHomesFor(world, BuildingKind.HerbalistsHut);
                if (hut is not null) { hut.Store.Receive(Goods.Remedy, left); left = 0; }
            }

            loop.StepOnce();
            if (world.Tick % (ulong)perDay != 0UL) { continue; }

            int fy = openAt is ulong oa ? (int)((world.Tick - oa) / (ulong)perYear) : -1;
            int atOnce = 0;
            foreach (Villager v in world.Villagers)
            {
                if (v.Alive && v.FeverDay > 0)
                {
                    atOnce++;
                    if (seen.Add((v.Id, v.FeverYear)))
                    {
                        firstCase ??= world.Tick;
                        onset[v.Id] = world.Tick;
                        casesByWinter[fy] = casesByWinter.GetValueOrDefault(fy) + 1;
                    }
                }

                if (!v.Alive && !dead0.Contains(v.Id) && v.CauseOfDeath == CauseOfDeath.Fever && counted.Add(v.Id))
                {
                    deadByWinter[fy] = deadByWinter.GetValueOrDefault(fy) + 1;
                }
            }

            if (atOnce >= 3) { outbreak ??= world.Tick; }
            if (atOnce >= 3 && lowAt is ulong lw && world.Tick >= lw + (ulong)(2 * perYear)) { infAt ??= world.Tick; }
            if (atOnce >= 3 && firstCase is ulong fc && world.Tick >= fc + (ulong)(2 * perYear)) { infFever ??= world.Tick; }

            // the founder who knows herbs: one visit a day, from the cart's chest
            if (healer is { Alive: true } && !hutUp && left > 0)
            {
                if (healer.FeverDay > 0 && healer.TendedBy == 0) { Tend(world, healer, healer); left--; byHealer++; }
                else if (healer.FeverDay == 0)
                {
                    GridPos cart = world.TheCart?.Position.ToTile() ?? world.Map.FoundingSite;
                    Villager? next = world.Villagers
                        .Where(v => v.Alive && v.FeverDay > 0 && v.TendedBy == 0 && onset.ContainsKey(v.Id)
                            && world.Tick - onset[v.Id] >= (ulong)Math.Max(perDay, world.TravelCost.TicksBetween(cart, world.RestingPoint(v).ToTile())))
                        .OrderBy(v => world.IsWeakAgainstFever(v) ? 0 : 1).ThenByDescending(v => v.FeverDay).ThenBy(v => v.Id).FirstOrDefault();
                    if (next is not null) { Tend(world, healer, next); left--; byHealer++; }
                }
            }
        }

        double Y(ulong? t) => t is ulong x ? Math.Round((double)x / perYear, 1) : -1;
        int D(int from, int to) => deadByWinter.Where(kv => kv.Key >= from && kv.Key < to).Sum(kv => kv.Value);
        string C(int k) => casesByWinter.GetValueOrDefault(k).ToString();
        _o.WriteLine($"ZZO {label} gate {gate} chest {chest} open {Y(openAt)} pop {popAtOpen} first {Y(firstCase)} outbreak {Y(outbreak)} "
            + $"low {Y(lowAt)} dead3 {D(0, 3)} dead {deadByWinter.Values.Sum()} c0 {C(0)} c1 {C(1)} c2 {C(2)} c3 {C(3)} left {left} "
            + $"byhealer {byHealer} end {world.Population} bands {world.BandsEverKnocked} infhut {Y(infAt)} inffever {Y(infFever)} healer {(healer is null ? "-" : $"{healer.Alive}/{healer.State}/{healer.CauseOfDeath}/{healer.AgeYears}")}");
    }

    private static bool Gate(string gate, SimWorld world) => gate switch
    {
        "nomads" => world.BandsEverKnocked > 0,
        _ when gate.StartsWith("pop", StringComparison.Ordinal) => world.Population >= int.Parse(gate[3..]),
        _ when gate.StartsWith("either", StringComparison.Ordinal) => world.BandsEverKnocked > 0 || world.Population >= int.Parse(gate[6..]),
        _ => true,
    };

    private static void Tend(SimWorld world, Villager healer, Villager patient)
    {
        patient.TendedBy = healer.Id;
        int kept = Math.Max(0, world.Config.FeverDays - patient.FeverDay) * world.TendedDaysLeftPercent() / 100;
        patient.FeverDay = world.Config.FeverDays - kept;
        if (patient.State == VillagerState.SickInBed)
        {
            patient.ActionTicksRemaining = Math.Min(patient.ActionTicksRemaining, (kept + 1) * world.Config.TicksPerDay);
        }
    }

    public static IEnumerable<object[]> Seeds()
    {
        IEnumerable<int> seeds = Enumerable.Range(1, 24);
        if (Environment.GetEnvironmentVariable("ZZ_SEEDS") is string listed) { seeds = listed.Split(',').Select(int.Parse); }
        return seeds.Select(s => new object[] { s });
    }

    public static IEnumerable<object[]> Folders()
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return new[] { new object[] { "none" } }; }
        return Directory.GetDirectories(root).Select(d => new object[] { Path.GetFileName(d) });
    }
}

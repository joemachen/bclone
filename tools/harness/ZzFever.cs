using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D952's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there
// before any commit (D420). `specs/health.md §6` (W6 piece 2): before a fever number is typed, who a winter's fever would find,
// how it would pass round a home, who would die of it untended, how many remedies a winter wants, and whether one herbalist
// keeps up.
//
// Nothing of fever exists in the sim, so it is OVERLAID: the village is stepped as `main` plays it (piece 1's diet and its
// five days in bed included), and on each winter day a side model — its own seeded generator, one per arm, never the world's —
// gives fevers to the people the village actually has that day, under the roofs they actually share. ⚠️ The overlay does not
// feed back: a person the side model kills lives on in the sim. So its deaths are a rate against the people a winter has, not a
// history; once built, the real code is measured again (as D941 did for piece 1).
//
// Who is weak (§6.1): the run down (PlainSeasons ≥ health_run_down_seasons), the old (LifeStage.Elder — frail vigour), and the
// very young (under five). Everyone else is a well adult or a well child of five or more.
//
// Each arm: a weak person starts a fever on a winter day with a chance of 1 in StartWeak (the run down 1 in StartRunDown), a
// well one 1 in StartWell (0 = never); each fevered housemate passes it with 1 in PassWeak / PassWell a day; a fever lasts Days;
// one fever a person a winter. Untended, a weak person dies on a fevered day with 1 in KillOneIn. Two herbalist models, one
// herbalist each, a queue in onset order with the weak first:
//   visit — the herbalist walks from the hut (posed at the founding site) to the home, sits VisitDays with the patient, and walks
//           back; the patient is tended from the day the herbalist arrives;
//   sit   — the herbalist walks there and sits with one patient until they get up (what is left, halved), then walks back.
// The walk is the sim's own (TravelCost.TicksBetween, a tile a tick, four ticks a day), rounded up to whole days.
// A tended patient gets up in half the time and never dies; a waiting one may.
//
//   OnSaves   — ZZ_SAVES (a folder of COPIES of Joe's saves, the newest .save in each sub-folder), ZZ_YEARS (5) on; lived-in only.
//   OnPlayed  — the played opening on the shipped file (forage alone for ever: everyone run down by Year 3), a granary and a
//               warehouse at Year 3, seeds ZZ_SEEDS (1–24), ZZ_YEARS (30).   ZZ_PLAYED=1
//   OnEvery   — the played opening with a lodge, a fishery and a farm raised free (a varied village: nobody run down), ZZ_YEARS
//               (30).   ZZ_EVERY=1
// Lines: ZZW one a winter (who it finds at its first day: run down, old, very young, well; homes with a weak person, with two;
// the autumn-turn run-down count the foretelling would say); ZZF one an arm a run (cases started and caught, by who; peak sick at
// once; person-days fevered; deaths untended by who; deaths with one herbalist, visit and sit; the longest wait; remedies used).
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzFever --logger "console;verbosity=detailed"`; delete.
public sealed class ZzFever
{
    private readonly ITestOutputHelper _o;

    public ZzFever(ITestOutputHelper o) => _o = o;

    // CrisisFrom: the fever's day (1 = its first) from which an untended weak patient may die; before it, nobody does.
    // AtHomes: the hut stands at the home with the least walk to every other (the player's best spot) rather than the founding site.
    private sealed record Arm(string Name, int StartRunDown, int StartWeak, int StartWell, int PassWeak, int PassWell, int Days, int KillOneIn, int VisitDays,
        int CrisisFrom = 1, bool AtHomes = false);

    private static readonly Arm[] Arms =
    {
        // the diet's fever: only the run down start one; it passes under a roof
        new("diet-crisis", 90, 0, 0, 12, 60, 10, 30, 1, 5, true),
        // anyone's: every winter brings some, the weak far more
        new("mild", 90, 480, 2400, 12, 60, 8, 40, 1),
        new("mild-homes", 90, 480, 2400, 12, 60, 8, 40, 1, 1, true),
        new("mild-crisis", 90, 480, 2400, 12, 60, 10, 30, 1, 5, true),
        new("harsh-crisis", 40, 120, 600, 6, 30, 10, 20, 1, 5, true),
    };

    private enum Who { RunDown, Old, Young, Well }

    private sealed class Person
    {
        public int Fever;      // fevered days left; 0 = not fevered
        public int DaysIn;     // fevered days so far
        public bool HadOne;    // one a winter
        public bool Dead;      // dead in the side model (untended arm)
        public Who Who;
    }

    private sealed class Totals
    {
        public int[] Started = new int[4];
        public int[] Caught = new int[4];
        public int[] Died = new int[4];
        public int DiedVisit, DiedSit, Peak, LongestWaitVisit, LongestWaitSit, Remedies;
        public long FeverDays;
        public List<int> Walks = new();
        public int Winters, WintersWithFever, ThisWinter, MaxInAWinter, AliveAtMax;
    }

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder)
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "5");
        string file = Directory.GetFiles(Path.Combine(root, folder), "*.save").OrderByDescending(File.GetLastWriteTimeUtc).First();
        SaveOpened opened = SaveFile.Open(file, ShippedConfig.Load());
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
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load() with { Seed = (ulong)seed }, new Kith.Sim.Logging.InMemoryLogSink());
        ColdStartTests.PlayTheOpening(loop.World);
        Measure($"played{seed}", loop, years, markAt: 3);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnEvery(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_EVERY") != "1") { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "30");
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load() with { Seed = (ulong)seed }, new Kith.Sim.Logging.InMemoryLogSink());
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        HuntingTests.RaiseALodgeFor(world);
        FishingTests.RaiseAFishery(world);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, 3);
        Measure($"every{seed}", loop, years, markAt: 3);
    }

    private void Measure(string label, SimLoop loop, int years, int markAt)
    {
        SimWorld world = loop.World;
        SimConfig config = world.Config;
        int y0 = world.Clock.Year, alive0 = world.Population;
        var people = Arms.Select(_ => new Dictionary<int, Person>()).ToArray();
        var totals = Arms.Select(_ => new Totals()).ToArray();
        var rngs = Arms.Select((_, k) => new Random(unchecked((int)world.Config.Seed * 31 + k * 7919 + alive0))).ToArray();
        // the herbalist queues: per arm, per model (0 visit, 1 sit), the patients waiting and the day the herbalist is free
        var queues = Arms.Select(_ => new[] { new List<(int Id, int Since)>(), new List<(int Id, int Since)>() }).ToArray();
        var freeOn = Arms.Select(_ => new int[2]).ToArray();
        var onsets = Arms.Select(_ => new Dictionary<int, int>()).ToArray();
        GridPos hut = world.Map.FoundingSite;
        var tended = Arms.Select(_ => new[] { new Dictionary<int, int>(), new Dictionary<int, int>() }).ToArray();
        var deadIn = Arms.Select(_ => new[] { new HashSet<int>(), new HashSet<int>() }).ToArray();
        // per model, the fever days left of a patient (tended halves what is left)
        var feverIn = Arms.Select(_ => new[] { new Dictionary<int, int>(), new Dictionary<int, int>() }).ToArray();
        int day = 0;
        bool wasWinter = world.Clock.Season == Season.Winter;
        int autumnRunDown = -1;

        for (int t = 0; t < config.TicksPerYear * years; t++)
        {
            if (markAt > 0 && t == config.TicksPerYear * markAt)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            loop.StepOnce();
            if (world.Tick % (ulong)config.TicksPerDay != 0UL) { continue; }
            day++;
            bool winter = world.Clock.Season == Season.Winter;
            if (world.Clock.Season == Season.Fall && world.Tick % ((ulong)config.TicksPerDay * (ulong)config.DaysPerSeason) == 0UL)
            {
                autumnRunDown = world.RunDownCount();
            }

            if (winter && !wasWinter)
            {
                // a winter's first day: who it finds
                var living = world.Villagers.Where(v => v.Alive).ToList();
                int rd = living.Count(v => WhoIs(v, config) == Who.RunDown), old = living.Count(v => WhoIs(v, config) == Who.Old),
                    young = living.Count(v => WhoIs(v, config) == Who.Young), well = living.Count - rd - old - young;
                var byHome = living.GroupBy(v => v.HouseholdId).Select(g => g.Count(v => WhoIs(v, config) != Who.Well)).ToList();
                var homes = world.Households.Where(h => h.HomeTile is not null && world.LivingMembersOf(h) > 0).Select(h => h.HomeTile!.Value).Distinct().ToList();
                if (homes.Count > 0)
                {
                    hut = homes.OrderBy(a => homes.Sum(b => (long)Math.Min(world.TravelCost.TicksBetween(a, b), 400))).First();
                }

                int beyond12 = homes.Count(h => world.TravelCost.TicksBetween(hut, h) > 12), beyond20 = homes.Count(h => world.TravelCost.TicksBetween(hut, h) > 20);
                _o.WriteLine($"ZZH {label} Y{world.Clock.Year} homes {homes.Count} beyond12 {beyond12} beyond20 {beyond20} fromFounding>12 {homes.Count(h => world.TravelCost.TicksBetween(world.Map.FoundingSite, h) > 12)}");
                _o.WriteLine($"ZZW {label} Y{world.Clock.Year} alive {living.Count} rundown {rd} old {old} young {young} well {well} "
                    + $"homes {byHome.Count} withWeak {byHome.Count(n => n >= 1)} withTwoWeak {byHome.Count(n => n >= 2)} autumnRunDown {autumnRunDown}");
                for (int a = 0; a < Arms.Length; a++)
                {
                    totals[a].Winters++;
                    totals[a].ThisWinter = 0;
                    foreach (Person p in people[a].Values) { p.HadOne = false; p.Fever = 0; }
                    for (int m = 0; m < 2; m++) { queues[a][m].Clear(); feverIn[a][m].Clear(); tended[a][m].Clear(); }
                }
            }

            wasWinter = winter;
            if (!winter) { continue; }

            for (int a = 0; a < Arms.Length; a++)
            {
                Step(world, config, Arms[a], people[a], totals[a], rngs[a], queues[a], onsets[a], hut, freeOn[a], tended[a], deadIn[a], feverIn[a], day);
            }
        }

        for (int a = 0; a < Arms.Length; a++)
        {
            Totals s = totals[a];
            _o.WriteLine($"ZZF {Arms[a].Name} {label} Y{y0}+{years} alive {alive0}->{world.Population} winters {s.Winters} withFever {s.WintersWithFever} "
                + $"started rd/old/young/well {string.Join("/", s.Started)} caught {string.Join("/", s.Caught)} peak {s.Peak} feverDays {s.FeverDays} "
                + $"diedUntended {string.Join("/", s.Died)} diedVisit {s.DiedVisit} diedSit {s.DiedSit} waitVisit {s.LongestWaitVisit} waitSit {s.LongestWaitSit} remedies {s.Remedies} maxInAWinter {s.MaxInAWinter} of {s.AliveAtMax} walkTicks p50/p90/max {Pct(s.Walks, 50)}/{Pct(s.Walks, 90)}/{(s.Walks.Count == 0 ? 0 : s.Walks.Max())}");
        }
    }

    private static int Pct(List<int> xs, int p) => xs.Count == 0 ? 0 : xs.OrderBy(x => x).ElementAt(Math.Min(xs.Count - 1, xs.Count * p / 100));

    private static Who WhoIs(Villager v, SimConfig config) =>
        v.PlainSeasons >= config.HealthRunDownSeasons ? Who.RunDown
        : v.LifeStage == LifeStage.Elder ? Who.Old
        : v.AgeYears < 5 ? Who.Young
        : Who.Well;

    private static void Step(SimWorld world, SimConfig config, Arm arm, Dictionary<int, Person> people, Totals s, Random rng,
        List<(int Id, int Since)>[] queue, Dictionary<int, int> onset, GridPos hut, int[] freeOn, Dictionary<int, int>[] tended, HashSet<int>[] deadIn, Dictionary<int, int>[] feverIn, int day)
    {
        var living = world.Villagers.Where(v => v.Alive).ToList();
        foreach (Villager v in living)
        {
            if (!people.TryGetValue(v.Id, out Person? p)) { p = new Person(); people[v.Id] = p; }
            p.Who = WhoIs(v, config);
        }

        // fevered housemates, counted before anyone new falls ill today
        var sickIn = new Dictionary<int, int>();
        foreach (Villager v in living)
        {
            if (people[v.Id].Fever > 0 && !people[v.Id].Dead) { sickIn[v.HouseholdId] = sickIn.GetValueOrDefault(v.HouseholdId) + 1; }
        }

        bool any = false;
        foreach (Villager v in living)
        {
            Person p = people[v.Id];
            if (p.Dead || p.Fever > 0 || p.HadOne) { continue; }
            bool weak = p.Who != Who.Well;
            int start = p.Who == Who.RunDown ? arm.StartRunDown : weak ? arm.StartWeak : arm.StartWell;
            bool ill = start > 0 && rng.Next(start) == 0;
            bool caught = false;
            int pass = weak ? arm.PassWeak : arm.PassWell;
            for (int k = 0; !ill && pass > 0 && k < sickIn.GetValueOrDefault(v.HouseholdId); k++)
            {
                if (rng.Next(pass) == 0) { ill = true; caught = true; }
            }

            if (!ill) { continue; }
            p.Fever = arm.Days;
            p.DaysIn = 0;
            p.HadOne = true;
            (caught ? s.Caught : s.Started)[(int)p.Who]++;
            if (++s.ThisWinter > s.MaxInAWinter) { s.MaxInAWinter = s.ThisWinter; s.AliveAtMax = living.Count; }
            any = true;
            for (int m = 0; m < 2; m++)
            {
                if (!deadIn[m].Contains(v.Id))
                {
                    queue[m].Add((v.Id, day));
                    onset[v.Id] = day;
                    feverIn[m][v.Id] = arm.Days;
                    s.Remedies += m == 0 ? 1 : 0;
                }
            }
        }

        if (any && s.Winters > s.WintersWithFever) { s.WintersWithFever = s.Winters; }

        // untended: a fevered day for each, the weak may die
        int sickNow = 0;
        foreach (Villager v in living)
        {
            Person p = people[v.Id];
            if (p.Dead || p.Fever == 0) { continue; }
            sickNow++;
            s.FeverDays++;
            p.DaysIn++;
            if (p.Who != Who.Well && p.DaysIn >= arm.CrisisFrom && rng.Next(arm.KillOneIn) == 0)
            {
                p.Dead = true;
                s.Died[(int)p.Who]++;
                continue;
            }

            p.Fever--;
        }

        s.Peak = Math.Max(s.Peak, sickNow);

        // one herbalist, two ways
        for (int m = 0; m < 2; m++)
        {
            // the weak first, then onset order
            queue[m].Sort((x, y) =>
            {
                int wx = people[x.Id].Who == Who.Well ? 1 : 0, wy = people[y.Id].Who == Who.Well ? 1 : 0;
                return wx != wy ? wx.CompareTo(wy) : x.Since.CompareTo(y.Since);
            });
            while (freeOn[m] <= day && queue[m].Count > 0)
            {
                (int id, int since) = queue[m][0];
                queue[m].RemoveAt(0);
                if (!feverIn[m].ContainsKey(id)) { continue; }
                Villager who = world.Villagers.First(v => v.Id == id);
                int walk = world.FindHousehold(who.HouseholdId) is { HomeTile: GridPos home }
                    ? world.TravelCost.TicksBetween(arm.AtHomes ? hut : world.Map.FoundingSite, home) : 0;
                if (walk == TravelCostField.Unreachable) { walk = 0; }
                int walkDays = (walk + config.TicksPerDay - 1) / config.TicksPerDay;
                if (m == 0) { s.Walks.Add(walk); }
                tended[m][id] = day + walkDays;
                int wait = day - since + walkDays;
                if (m == 0) { s.LongestWaitVisit = Math.Max(s.LongestWaitVisit, wait); }
                else { s.LongestWaitSit = Math.Max(s.LongestWaitSit, wait); }
                int left = Math.Max(0, feverIn[m][id] - walkDays);
                feverIn[m][id] = walkDays + (left + 1) / 2;
                freeOn[m] = day + 2 * walkDays + (m == 0 ? arm.VisitDays : Math.Max(1, (left + 1) / 2));
            }

            foreach (int id in feverIn[m].Keys.ToList())
            {
                bool safe = tended[m].TryGetValue(id, out int from) && day >= from;
                if (!safe && day - onset[id] + 1 >= arm.CrisisFrom && people[id].Who != Who.Well && rng.Next(arm.KillOneIn) == 0)
                {
                    deadIn[m].Add(id);
                    feverIn[m].Remove(id);
                    if (m == 0) { s.DiedVisit++; } else { s.DiedSit++; }
                    continue;
                }

                feverIn[m][id]--;
                if (feverIn[m][id] <= 0) { feverIn[m].Remove(id); }
            }
        }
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

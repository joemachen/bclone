using Kith.Sim.Core;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D986's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). Joe (2026-11-29): "revisit the infirmary unlock trigger vs the herbalist hut unlock trigger to ensure they are
// 1) showing up at the right time, and 2) sufficiently spaced apart in time". When each candidate moment first comes in a fresh game:
//   ill      — the hut's trigger today: the village's first illness (piece 1's, or a first fever) — `FirstIllnessTick`;
//   fever    — the first fever of all;
//   athome   — the first fever caught from someone under the same roof (a housemate fevered the day before);
//   at2/at3/at4 — the first day 2 / 3 / 4 lie fevered at once (at3 is the infirmary's trigger today, `FirstOutbreakTick`);
//   five     — the first winter with five fevers or more;
//   death    — the first death of fever;
//   t5/t10/t20 — the first day the village's herbalists have tended 5 / 10 / 20 fevers (practice teaching it: DOING);
//   hutdeath — the first death of fever once a hut stands;
//   at3f2/at3f3 — the first day three lie fevered at once, at least 2 / 3 years after the first illness (a floor on the gap);
//   pop      — the people at each.
// A hut raised a season after the first illness, among the homes (ZzInfirmary's placement), its herbalist hired by the village as
// the game does — the player's answer to the hut's moment. Two sets, ZZ_YEARS (30) each, seeds ZZ_SEEDS (1–24):
//   OnPlayed  — the played opening, forage alone: everybody run down by Year 3 (the worst case);
//   OnEvery   — the same with a lodge, a fishery and a farm raised free: nobody run down (the well-fed case).
// One ZZU line a run, times in years from the founding (one decimal; -1 never).
//
// Copy in with ZzInfirmary.cs (its hut placement); `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzUnlocks
// --logger "console;verbosity=detailed"`; delete both.
public sealed class ZzUnlocks
{
    private readonly ITestOutputHelper _o;

    public ZzUnlocks(ITestOutputHelper o) => _o = o;

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnPlayed(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_PLAYED") != "1") { return; }
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load() with { Seed = (ulong)seed }, new Kith.Sim.Logging.InMemoryLogSink());
        ColdStartTests.PlayTheOpening(loop.World);
        Measure($"played{seed}", loop);
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnEvery(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_EVERY") != "1") { return; }
        SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load() with { Seed = (ulong)seed }, new Kith.Sim.Logging.InMemoryLogSink());
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        HuntingTests.RaiseALodgeFor(world);
        FishingTests.RaiseAFishery(world);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, 3);
        Measure($"every{seed}", loop);
    }

    private void Measure(string label, SimLoop loop)
    {
        SimWorld world = loop.World;
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "30");
        int perYear = world.Config.TicksPerYear, perDay = world.Config.TicksPerDay;
        var at = new Dictionary<string, (ulong Tick, int Pop)>();
        void Mark(string what) { if (!at.ContainsKey(what)) { at[what] = (world.Tick, world.Population); } }
        var seen = new HashSet<(int, int)>();
        var tendedSeen = new HashSet<(int, int)>();
        var homesYesterday = new HashSet<int>();
        var casesByWinter = new Dictionary<int, int>();
        ulong? hutAt = null;
        bool hut = false;
        var dead0 = world.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();

        for (int t = 0; t < perYear * years; t++)
        {
            if (t == perYear * 3)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            loop.StepOnce();
            if (world.FirstIllnessTick is ulong ill)
            {
                Mark("ill");
                hutAt ??= ill + (ulong)(perDay * world.Config.DaysPerSeason);
            }

            if (!hut && hutAt is ulong due && world.Tick >= due)
            {
                hut = true;
                ZzInfirmary.RaiseAHutAmongTheHomesFor(world, BuildingKind.HerbalistsHut);
            }

            if (world.FirstOutbreakTick is not null) { Mark("at3gate"); }
            if (world.Tick % (ulong)perDay != 0UL) { continue; }

            int atOnce = 0;
            var homes = new HashSet<int>();
            foreach (Villager v in world.Villagers)
            {
                if (!v.Alive || v.FeverDay == 0) { continue; }
                atOnce++;
                homes.Add(v.HouseholdId);
                if (v.TendedBy != 0 && tendedSeen.Add((v.Id, v.FeverYear)))
                {
                    if (tendedSeen.Count >= 5) { Mark("t5"); }
                    if (tendedSeen.Count >= 10) { Mark("t10"); }
                    if (tendedSeen.Count >= 20) { Mark("t20"); }
                }

                if (seen.Add((v.Id, v.FeverYear)))
                {
                    Mark("fever");
                    casesByWinter[v.FeverYear] = casesByWinter.GetValueOrDefault(v.FeverYear) + 1;
                    if (casesByWinter[v.FeverYear] >= 5) { Mark("five"); }
                    if (homesYesterday.Contains(v.HouseholdId)) { Mark("athome"); }
                }
            }

            homesYesterday = homes;
            if (atOnce >= 2) { Mark("at2"); }
            if (atOnce >= 3) { Mark("at3"); }
            if (atOnce >= 3 && world.FirstIllnessTick is ulong i0 && world.Tick >= i0 + (ulong)(2 * perYear)) { Mark("at3f2"); }
            if (atOnce >= 3 && world.FirstIllnessTick is ulong i1 && world.Tick >= i1 + (ulong)(3 * perYear)) { Mark("at3f3"); }
            if (atOnce >= 4) { Mark("at4"); }
            if (world.Villagers.Any(v => !v.Alive && !dead0.Contains(v.Id) && v.CauseOfDeath == CauseOfDeath.Fever))
            {
                Mark("death");
                if (hut) { Mark("hutdeath"); }
            }
        }

        string Y(string what) => at.TryGetValue(what, out var m) ? $"{(double)m.Tick / perYear:0.0}/{m.Pop}" : "-1/0";
        _o.WriteLine($"ZZU {label} ill {Y("ill")} fever {Y("fever")} athome {Y("athome")} at2 {Y("at2")} at3 {Y("at3")} at3gate {Y("at3gate")} "
            + $"at4 {Y("at4")} five {Y("five")} death {Y("death")} hutdeath {Y("hutdeath")} t5 {Y("t5")} t10 {Y("t10")} t20 {Y("t20")} at3f2 {Y("at3f2")} at3f3 {Y("at3f3")} end {world.Population}");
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

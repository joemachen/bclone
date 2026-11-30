using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D990's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ (with ZzInfirmary.cs, for its hut
// placement) to run and DELETED from there before any commit (D420). The founders' remedy chest and fever from outside, as BUILT
// (`health.md §7.11`), against piece 2 as built (ZZ_ARM=asbuilt: `founders_remedies` 0, `fever_arrives_people` 0). A hut is raised a
// season after the hut's moment (`FirstIllnessTick`) among the homes, its herbalist hired by the village — the player's answer.
// One ZZF line a run (years from the founding; -1 never): health shown (the first fever) · the hut's moment · the chest at the end ·
// the infirmary's moment · fever dead in the first three winters after the first fever and in all · people at the first fever · end.
//   OnPlayed — forage only (hungry); OnEvery — a lodge, a fishery and a farm raised free (well-fed). ZZ_YEARS (30), seeds 1–24.
public sealed class ZzFounders
{
    private readonly ITestOutputHelper _o;

    public ZzFounders(ITestOutputHelper o) => _o = o;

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

    private void Run(string label, int seed, bool varied)
    {
        string arm = Environment.GetEnvironmentVariable("ZZ_ARM") ?? "built";
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "30");
        SimConfig config = ShippedConfig.Load() with { Seed = (ulong)seed };
        if (arm == "asbuilt") { config = config with { FoundersRemedies = 0, FeverArrivesPeople = 0 }; }
        SimLoop loop = SimFactory.CreatePhase0(config, new Kith.Sim.Logging.InMemoryLogSink());
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        if (varied)
        {
            HuntingTests.RaiseALodgeFor(world);
            FishingTests.RaiseAFishery(world);
            Workplace farm = FarmFixtures.RaiseAFarm(world);
            FarmFixtures.GiveItGround(world, farm, 3);
        }

        int perYear = config.TicksPerYear;
        var dead0 = world.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();
        ulong? firstFever = null, hutAt = null;
        int popAtFever = 0, dead3 = 0, deadAll = 0;
        bool hut = false;
        var counted = new HashSet<int>();
        for (int t = 0; t < perYear * years; t++)
        {
            if (t == perYear * 3)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            if (!hut && world.FirstIllnessTick is ulong learned && world.Tick >= learned + (ulong)(config.TicksPerDay * config.DaysPerSeason))
            {
                hut = true;
                ZzInfirmary.RaiseAHutAmongTheHomesFor(world, BuildingKind.HerbalistsHut);
            }

            loop.StepOnce();
            if (firstFever is null && world.Villagers.Any(v => v.Alive && v.FeverDay > 0))
            {
                firstFever = world.Tick;
                popAtFever = world.Population;
            }

            hutAt ??= world.FirstIllnessTick;
            foreach (Villager v in world.Villagers)
            {
                if (!v.Alive && !dead0.Contains(v.Id) && v.CauseOfDeath == CauseOfDeath.Fever && counted.Add(v.Id))
                {
                    deadAll++;
                    if (firstFever is ulong ff && world.Tick < ff + (ulong)(3 * perYear)) { dead3++; }
                }
            }
        }

        double Y(ulong? x) => x is ulong v ? Math.Round((double)v / perYear, 1) : -1;
        _o.WriteLine($"ZZF {arm} {label} shown {Y(world.FirstFeverTick ?? firstFever)} fever {Y(firstFever)} hut {Y(hutAt)} chest {world.FoundersRemedies} "
            + $"infirmary {Y(world.FirstOutbreakTick)} dead3 {dead3} dead {deadAll} pop {popAtFever} end {world.Population} healer {world.FoundersHealerId}");
    }

    public static IEnumerable<object[]> Seeds() => Enumerable.Range(1, 24).Select(s => new object[] { s });
}

using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ 7C's MEASUREMENT (`specs/orchards-bees.md §6`) — Joe's own villages run on from his saves. Kept in tools/harness/,
// COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVES=<folder of save folders, a COPY>  ZZ_YEARS=6  dotnet test ... -c Release --filter FullyQualifiedName~ZzOrchard
//
// Per village (its newest save): one ZZO0 line read off the save — year, alive, the lifetime food made by good, the mean age
// of a parent at a child's birth (a generation in this game's years) and the mean age at death; then a ZZO line a year
// stepped: food made by good that year, eaten, alive, field tiles, the worker-years by trade (sampled daily), whether it was
// a dry year and the tiles it withered, the ale brewed and the tavern evenings sat.
public sealed class ZzOrchard
{
    private readonly ITestOutputHelper _o;

    public ZzOrchard(ITestOutputHelper o) => _o = o;

    [Fact]
    public void RunOnFromHisSaves()
    {
        string root = Environment.GetEnvironmentVariable("ZZ_SAVES") ?? throw new InvalidOperationException("ZZ_SAVES is a folder of save folders.");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "6", System.Globalization.CultureInfo.InvariantCulture);
        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(dir, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is null)
            {
                continue;
            }

            Run(Path.GetFileName(dir), newest, years);
        }
    }

    private void Run(string name, string path, int years)
    {
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZO0 {name} refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        SimConfig config = world.Config;
        int tpy = config.TicksPerYear;

        // A generation: the mean age of a parent at a child's birth, over every birth the village remembers.
        var byId = world.Villagers.ToDictionary(v => v.Id);
        long parentAgeSum = 0; int parentAges = 0;
        foreach (Villager child in world.Villagers)
        {
            foreach (int pid in new[] { child.ParentIds.First, child.ParentIds.Second })
            {
                if (pid > 0 && byId.TryGetValue(pid, out Villager? p) && child.BirthTick > p.BirthTick)
                {
                    parentAgeSum += (child.BirthTick - p.BirthTick) / tpy;
                    parentAges++;
                }
            }
        }

        string lifetime = string.Join(' ', Enum.GetValues<Goods>().Where(g => world.FoodEverProducedOf(g) > 0)
            .Select(g => $"{g}={world.FoodEverProducedOf(g)}"));
        _o.WriteLine($"ZZO0 {name} Y{world.Clock.Year} {world.Clock.Season} alive {world.Villagers.Count(v => v.Alive)} " +
            $"genYears {(parentAges > 0 ? (double)parentAgeSum / parentAges : 0):F1} (n {parentAges}) lifetime {lifetime} " +
            $"eatenEver {world.FoodEverEaten} drought {world.DroughtOn}/{world.DroughtShown} nextDry {world.NextDryYear} " +
            $"rotationKnownY {KnownYear(2)} standingKnownY {KnownYear(10)} firstMasterFarmerY {MasterYear(4)}");

        string KnownYear(int id) => world.FirstKnownOf(id) is FirstKnown k ? (k.Tick / (ulong)tpy).ToString(System.Globalization.CultureInfo.InvariantCulture) : "-";
        string MasterYear(int id) => world.FirstMasterOf(id) is FirstMaster m ? (m.Tick / (ulong)tpy).ToString(System.Globalization.CultureInfo.InvariantCulture) : "-";

        for (int y = 0; y < years; y++)
        {
            var madeBefore = Enum.GetValues<Goods>().ToDictionary(g => g, g => world.FoodEverProducedOf(g));
            int eatenBefore = world.FoodEverEaten;
            var workerDays = new Dictionary<JobKind, int>();
            int days = 0, withered = 0, evenings = 0, aleBefore = world.InStores(Goods.Ale);
            bool dry = false;
            int year = world.Clock.Year;
            for (int t = 0; t < tpy; t++)
            {
                loop.StepOnce();
                if (world.DryYearNow)
                {
                    dry = true;
                }

                withered = Math.Max(withered, world.WitheredTiles.Count);
                if (t % 4 == 0)
                {
                    days++;
                    foreach (Villager v in world.Villagers)
                    {
                        if (v.Alive && v.HasJob && world.FindWorkplace(v.WorkplaceId) is Workplace w)
                        {
                            workerDays[w.Kind] = workerDays.GetValueOrDefault(w.Kind) + 1;
                        }
                    }
                }
            }

            foreach (Workplace w in world.Workplaces)
            {
                evenings += w.EveningsThisSeason;
            }

            int field = 0, sown = 0;
            for (int i = 0; i < world.Map.Tiles.Count; i++)
            {
                Terrain tt = world.Map.Tiles[i];
                if (tt is Terrain.Field or Terrain.Sown or Terrain.Ripe) { field++; }
                if (tt is Terrain.Sown or Terrain.Ripe) { sown++; }
            }

            string made = string.Join(' ', Enum.GetValues<Goods>().Where(g => world.FoodEverProducedOf(g) > madeBefore[g])
                .Select(g => $"{g}={world.FoodEverProducedOf(g) - madeBefore[g]}"));
            string hands = string.Join(' ', workerDays.OrderBy(k => k.Key).Select(k => $"{k.Key}={(double)k.Value / days:F1}"));
            _o.WriteLine($"ZZO {name} Y{year} alive {world.Villagers.Count(v => v.Alive)} made {made} eaten {world.FoodEverEaten - eatenBefore} " +
                $"fieldTiles {field} dry {dry} withered {withered} aleStoredDelta {world.InStores(Goods.Ale) - aleBefore} hands {hands}");
        }
    }
}

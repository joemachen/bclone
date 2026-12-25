using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ 7D's MEASUREMENT (`specs/fields-garden.md §6`) — Joe's own villages read and run on from his saves. Kept in tools/harness/,
// COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVES=<folder of save folders, a COPY>  ZZ_YEARS=6  dotnet test ... -c Release --filter FullyQualifiedName~ZzGarden
//
// Per village (its newest save): one ZZG0 line read off the save — year, alive, households, homes by kind, the fenced yard's
// tiles per home (count, mean, min, max, none, four or more), the wood left (forest tiles), the lifetime food by good, who is
// on a plain diet and of what, the field tiles and how many lie beyond every well's and the river's reach. Then a ZZG line a
// year stepped (its gardens as the autumn ended: homes, beds, homes sown, beds sown and lifted, the lift; ZZ_BEDS and ZZ_BED_YIELD
// try another garden — D1386): food made by good, eaten, alive, a dry year and the tiles it withered (by crop), plain diets at the year's end.
public sealed class ZzGarden
{
    private readonly ITestOutputHelper _o;

    public ZzGarden(ITestOutputHelper o) => _o = o;

    [Fact]
    public void ReadAndRunOnHisSaves()
    {
        string root = Environment.GetEnvironmentVariable("ZZ_SAVES") ?? throw new InvalidOperationException("ZZ_SAVES is a folder of save folders.");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "6", System.Globalization.CultureInfo.InvariantCulture);
        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(dir, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is not null)
            {
                Run(Path.GetFileName(dir), newest, years);
            }
        }
    }

    private static string Plain(SimWorld world) =>
        string.Join(' ', world.Villagers.Where(v => v.Alive && v.PlainSeasons >= world.Config.HealthPlainDietSeasons)
            .GroupBy(v => v.PlainOn).OrderBy(g => g.Key).Select(g => $"{g.Key}={g.Count()}"));

    private void Run(string name, string path, int years)
    {
        // ZZ_BEDS and ZZ_BED_YIELD (D1386): another garden than the shipped one, the same saves.
        int Arm(string key, int shipped) =>
            int.TryParse(Environment.GetEnvironmentVariable(key), out int asked) ? asked : shipped;
        Kith.Sim.Config.SimConfig config = ShippedConfig.Load();
        config = config with { GardenBeds = Arm("ZZ_BEDS", config.GardenBeds), GardenYieldPerBed = Arm("ZZ_BED_YIELD", config.GardenYieldPerBed) };
        SaveOpened opened = SaveFile.Open(path, config);
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZG0 {name} refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        int tpy = world.Config.TicksPerYear;

        List<Household> homes = world.Households.Where(h => h.MemberIds.Count > 0).ToList();
        // ⚠️ The fence holds the house's own tiles too (D388): the yard is the fence less the plot's house — counted so since D1243,
        // when D1241's first numbers were found to include the house. `fenced` keeps the old count for the record.
        List<int> fenced = homes.Select(h => h.FencedTiles.Count).ToList();
        List<int> yards = homes.Select(h => h.HomeTile is GridPos at
            ? h.FencedTiles.Count(t => !world.PlotFor(at, h.HomeFacing, h.Id).House.Contains(t)) : 0).ToList();
        string kinds = string.Join(' ', homes.GroupBy(h => h.HomeKind).OrderBy(g => g.Key).Select(g => $"{g.Key}={g.Count()}"));
        int forest = 0, field = 0, dryField = 0;
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            Terrain t = world.Map.Tiles[i];
            if (t == Terrain.Forest)
            {
                forest++;
            }

            if (t is Terrain.Field or Terrain.Sown or Terrain.Ripe)
            {
                field++;
                if (!world.IsWatered(new GridPos(world.Map.MinX + (i % world.Map.Width), world.Map.MinY + (i / world.Map.Width))))
                {
                    dryField++;
                }
            }
        }

        string lifetime = string.Join(' ', Enum.GetValues<Goods>().Where(g => world.FoodEverProducedOf(g) > 0)
            .Select(g => $"{g}={world.FoodEverProducedOf(g)}"));
        _o.WriteLine($"ZZG0 {name} Y{world.Clock.Year} {world.Clock.Season} alive {world.Villagers.Count(v => v.Alive)} homes {homes.Count} ({kinds}) " +
            $"yards n{yards.Count} mean {(yards.Count > 0 ? yards.Average() : 0):F1} min {(yards.Count > 0 ? yards.Min() : 0)} max {(yards.Count > 0 ? yards.Max() : 0)} " +
            $"none {yards.Count(y => y == 0)} four+ {yards.Count(y => y >= 4)} beds {yards.Sum(y => Math.Min(world.Config.GardenBeds, y))} fencedMean {(fenced.Count > 0 ? fenced.Average() : 0):F1} cottageOrManor {homes.Count(h => h.HomeKind is BuildingKind.Cottage or BuildingKind.Manor)} gardenBeds {homes.Where(h => h.HomeKind is BuildingKind.Cottage or BuildingKind.Manor).Select(h => yards[homes.IndexOf(h)]).Sum(y => Math.Min(world.Config.GardenBeds, y))} forest {forest} fieldTiles {field} beyondWater {dryField} " +
            $"orchard {world.OrchardLearned} plain [{Plain(world)}] lifetime {lifetime} eatenEver {world.FoodEverEaten}");

        for (int y = 0; y < years; y++)
        {
            var madeBefore = Enum.GetValues<Goods>().ToDictionary(g => g, g => world.FoodEverProducedOf(g));
            int eatenBefore = world.FoodEverEaten;
            int withered = 0;
            string witheredBy = string.Empty;
            bool dry = false;
            int year = world.Clock.Year;
            string gardens = string.Empty;
            for (int t = 0; t < tpy; t++)
            {
                loop.StepOnce();
                dry |= world.DryYearNow;
                if (world.Clock.Season == Season.Fall)
                {
                    List<Garden> dug = world.Households.Where(h => h.Garden is not null).Select(h => h.Garden!).ToList();
                    gardens = $"gardens {dug.Count} beds {dug.Sum(g => g.Beds.Count)} sownHomes {dug.Count(g => g.Ready > 0)} sown {dug.Sum(g => g.Ready)} lifted {dug.Sum(g => g.Lifted)} gathered {dug.Sum(g => g.Gathered)}";
                }

                if (world.WitheredTiles.Count > withered)
                {
                    withered = world.WitheredTiles.Count;
                    witheredBy = string.Join(',', world.WitheredTiles.GroupBy(p => world.Map.CropAt(p)).Select(g => $"crop{g.Key}={g.Count()}"));
                }
            }

            string made = string.Join(' ', Enum.GetValues<Goods>().Where(g => world.FoodEverProducedOf(g) > madeBefore[g])
                .Select(g => $"{g}={world.FoodEverProducedOf(g) - madeBefore[g]}"));
            _o.WriteLine($"ZZG {name} Y{year} alive {world.Villagers.Count(v => v.Alive)} homes {world.Households.Count(h => h.MemberIds.Count > 0)} " +
                $"made {made} eaten {world.FoodEverEaten - eatenBefore} dry {dry} withered {withered} [{witheredBy}] plain [{Plain(world)}] {gardens}");
        }
    }
}

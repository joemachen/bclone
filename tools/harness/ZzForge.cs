using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE FORGE'S FIRING MEASURED (`specs/materials.md §12` call 1, D1274) — Joe's smithies read from copies of his saves. Kept in
// tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVES=<folder of save folders, a COPY made with cp -rp>  ZZ_YEARS=2  dotnet test ... --filter FullyQualifiedName~ZzForge
//
// Per village (its newest save): one ZZF0 line per smithy — what it forges, its smiths, why the forge is cold now. Then a day at a time
// for ZZ_YEARS years, each smithy's day is sorted by WhyTheForgeIsCold: forging (null), its limit met, the winter's firewood, or no
// store holding the whole recipe — and of those, the days the recipe lay in the village all the same (iron in one store, firewood in
// another: the days the woodpile rule would have lit it). ZZF lines a year: those counts and what it made.
public sealed class ZzForge
{
    private readonly ITestOutputHelper _o;

    public ZzForge(ITestOutputHelper o) => _o = o;

    [Fact]
    public void ReadHisSmithies()
    {
        string root = Environment.GetEnvironmentVariable("ZZ_SAVES") ?? throw new InvalidOperationException("ZZ_SAVES is a folder of save folders.");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(dir, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is not null)
            {
                Run(Path.GetFileName(dir), newest, years);
            }
        }
    }

    private void Run(string name, string path, int years)
    {
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZF0 {name} refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        List<Workplace> smithies = world.Workplaces.Where(w => w.Kind == JobKind.Smith && !w.IsSite).ToList();
        _o.WriteLine($"ZZF0 {name} Y{world.Clock.Year} {world.Clock.Season} alive {world.Villagers.Count(v => v.Alive)} smithies {smithies.Count} "
            + $"iron {world.InStores(Goods.Iron)} firewood {world.InStores(Goods.Firewood)} tools {world.InStores(Goods.Tools)} ironTools {world.InStores(Goods.IronTools)}");
        foreach (Workplace s in smithies)
        {
            _o.WriteLine($"ZZF0 {name}   {s.Name} forges {world.GoodsCatalog.NameOf(s.ForgeGood)} smiths {s.WorkerIds.Count}/{s.Places} closed {s.Closed} "
                + $"made {string.Join(",", s.MadeEver.Select(kv => $"{kv.Key}={kv.Value}"))} | {world.WhyTheForgeIsCold(s) ?? "can forge"}");
        }

        int day = world.Config.TicksPerDay;
        int daysAYear = world.Config.TicksPerYear / day;
        for (int y = 0; y < years; y++)
        {
            int year = world.Clock.Year;
            var counts = smithies.ToDictionary(s => s.Id, _ => new int[5]); // forging, limit, winter, nostore, nostore-but-in-the-village
            var made0 = smithies.ToDictionary(s => s.Id, s => s.MadeEver.Values.Sum());
            for (int d = 0; d < daysAYear; d++)
            {
                for (int t = 0; t < day; t++)
                {
                    loop.StepOnce();
                }

                foreach (Workplace s in smithies.Where(s => !s.IsSite && world.Workplaces.Contains(s)))
                {
                    int[] c = counts[s.Id];
                    string? why = world.WhyTheForgeIsCold(s);
                    if (why is null)
                    {
                        c[0]++;
                    }
                    else if (why.Contains("you asked the village to keep", StringComparison.Ordinal))
                    {
                        c[1]++;
                    }
                    else if (why.Contains("firewood", StringComparison.Ordinal) && !why.Contains("no store within reach", StringComparison.Ordinal))
                    {
                        c[2]++;
                    }
                    else
                    {
                        c[3]++;
                        if (InTheVillage(world, s.ForgeGood))
                        {
                            c[4]++;
                        }
                    }
                }
            }

            foreach (Workplace s in smithies)
            {
                int[] c = counts[s.Id];
                _o.WriteLine($"ZZF {name} Y{year} {s.Name} smiths {s.WorkerIds.Count} days forging-ok {c[0]} limit {c[1]} winter {c[2]} noStore {c[3]} "
                    + $"(recipe in the village apart {c[4]}) made {s.MadeEver.Values.Sum() - made0[s.Id]} | iron {world.InStores(Goods.Iron)} "
                    + $"firewood {world.InStores(Goods.Firewood)} where-iron [{Where(world, Goods.Iron)}]");
            }
        }
    }

    /// <summary>Whether each good of the tool's recipe lies, in its amount, in some store other than the market — not necessarily one.</summary>
    private static bool InTheVillage(SimWorld world, Goods tool) =>
        world.GoodsCatalog[tool].ForgedFrom.All(c => world.StoreBuildings.Any(s => s.Kind != StoreKind.Market && s.Store[c.Goods] >= c.Amount));

    private static string Where(SimWorld world, Goods goods) =>
        string.Join(",", world.StoreBuildings.Where(s => s.Store[goods] > 0).Select(s => $"{s.Kind}:{s.Store[goods]}/fw{s.Store[Goods.Firewood]}"));
}

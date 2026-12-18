using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE BRICK HEARTH MEASURED (`specs/materials.md §13.5`, D1274) — Joe's villages read from copies of his saves. Kept in
// tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVES=<folder of save folders, a COPY made with cp -rp>  ZZ_YEARS=2  [ZZ_HEARTHS=0]  dotnet test ... --filter FullyQualifiedName~ZzWarmth
//
// Per village (its newest save): the kiln and the mason's yard learned, a clay pit and a kiln raised where none stands (the test
// fixture's `RaiseA`), and — unless ZZ_HEARTHS=0, the control — a brick hearth asked in every house that may have one, again at each
// season's turn. ZZW0 once; ZZW a season: hearths built and waiting, bricks made and held, the winter's burn (every house's
// `WinterFirewoodOf`, summed), firewood held, woodcutters at work, alive.
public sealed class ZzWarmth
{
    private readonly ITestOutputHelper _o;

    public ZzWarmth(ITestOutputHelper o) => _o = o;

    [Fact]
    public void ReadHisHearths()
    {
        string root = Environment.GetEnvironmentVariable("ZZ_SAVES") ?? throw new InvalidOperationException("ZZ_SAVES is a folder of save folders.");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "2", System.Globalization.CultureInfo.InvariantCulture);
        bool hearths = Environment.GetEnvironmentVariable("ZZ_HEARTHS") != "0";
        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(dir, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is not null)
            {
                Run(Path.GetFileName(dir), newest, years, hearths);
            }
        }
    }

    private void Run(string name, string path, int years, bool hearths)
    {
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZW0 {name} refused {opened.Refusal}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        if (world.Villagers.Count(v => v.Alive) < 10)
        {
            _o.WriteLine($"ZZW0 {name} skipped: {world.Villagers.Count(v => v.Alive)} alive");
            return;
        }

        (world.MasonsYardLearned, world.KilnLearned) = (true, true);
        foreach ((BuildingKind kind, JobKind trade) in new[] { (BuildingKind.ClayPit, JobKind.ClayDigger), (BuildingKind.Kiln, JobKind.Potter) })
        {
            if (!world.Workplaces.Any(w => w.Kind == trade && !w.IsSite))
            {
                FoodChainTests.RaiseA(world, kind);
            }
        }

        foreach (Goods g in new[] { Goods.Clay, Goods.Bricks, Goods.RoofTiles })
        {
            if (world.StockLimits.For(g) is null && world.Config.StartingStockLimits.TryGetValue(world.GoodsCatalog.NameOf(g), out int limit))
            {
                world.StockLimits.Set(g, limit);
            }
        }

        int homes = world.Households.Count(h => h.HasHome && !h.HomeClosed);
        _o.WriteLine($"ZZW0 {name} Y{world.Clock.Year} {world.Clock.Season} alive {world.Villagers.Count(v => v.Alive)} homes {homes} "
            + $"kinds {string.Join(",", world.Households.Where(h => h.HasHome).GroupBy(h => h.HomeKind).Select(g => $"{g.Key}:{g.Count()}"))} "
            + $"burn {Burn(world)} firewood {world.InStores(Goods.Firewood)} hearths {(hearths ? "asked" : "CONTROL")}");

        int season = world.Config.TicksPerSeason;
        int bricksMade0 = Made(world);
        for (int s = 0; s < years * 4; s++)
        {
            int asked = 0;
            if (hearths)
            {
                foreach (Household h in world.Households.Where(h => world.HearthOffered(h)).ToList())
                {
                    asked += world.BuildAHearth(h).Allowed ? 1 : 0;
                }
            }

            int wood0 = world.LogsEverFelled;
            loop.Step(season);
            _o.WriteLine($"ZZW {name} Y{world.Clock.Year} {world.Clock.Season} asked {asked} built {world.Households.Count(h => h.BrickHearth)} "
                + $"waiting {world.Workplaces.Count(w => w.Construction is { BuildsAHearth: true })} bricksMade {Made(world) - bricksMade0} "
                + $"bricks {world.InStores(Goods.Bricks)} burn {Burn(world)} firewood {world.InStores(Goods.Firewood)} "
                + $"woodcutters {world.Workplaces.Where(w => w.Kind == JobKind.Woodcutter && !w.IsSite).Sum(w => w.WorkerIds.Count)} "
                + $"logs+{world.LogsEverFelled - wood0} alive {world.Villagers.Count(v => v.Alive)}");
        }
    }

    private static int Burn(SimWorld world) => world.Households.Where(h => h.HasHome && !h.HomeClosed).Sum(world.WinterFirewoodOf);

    private static int Made(SimWorld world) =>
        world.Workplaces.Where(w => w.Kind == JobKind.Potter).Sum(w => w.MadeEverOf(Goods.Bricks));
}

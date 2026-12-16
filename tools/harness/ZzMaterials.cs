using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ 7H's MEASUREMENT (`specs/materials.md §6`) — Joe's own villages read from his saves. Kept in tools/harness/, COPIED into
// tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVES=<folder of save folders, a COPY made with cp -rp>  ZZ_YEARS=2  dotnet test ... -c Release --filter FullyQualifiedName~ZzMaterials
//
// Per village (its newest save, by file time — copy with `cp -rp`, D1251): one ZZH0 line — year, alive, households; the counters a
// 7H unlock would read (logs ever felled, stone dug by hand, bread ever baked), what stands (quarries, bakeries, the church, the great
// library, the fountain), whether the later buildings are learned, the logs and stone held; and the fire's reach — buildings that
// could burn, hearths among them, hearths with no well near (the ones a dry summer marks).
// ZZ_YEARS > 0 steps on and prints a ZZH line a year: logs felled, stone quarried (the quarries' own counts), bread baked.
// ZZ_POSE=1 (the built code, D1255): the four 7H nodes learned, a sawpit, a mason's yard, a clay pit and a kiln raised (the test
// fixture's `RaiseA`), and each year a ZZHP line: what each made, what the sites took, and whether a church could be marked.
public sealed class ZzMaterials
{
    private readonly ITestOutputHelper _o;

    public ZzMaterials(ITestOutputHelper o) => _o = o;

    [Fact]
    public void ReadHisMaterials()
    {
        string root = Environment.GetEnvironmentVariable("ZZ_SAVES") ?? throw new InvalidOperationException("ZZ_SAVES is a folder of save folders.");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        bool pose = Environment.GetEnvironmentVariable("ZZ_POSE") == "1";
        if (Environment.GetEnvironmentVariable("ZZ_FRESH") == "1")
        {
            Steps("fresh", SimFactory.CreatePhase0(ShippedConfig.Load(), new Kith.Sim.Logging.InMemoryLogSink()), years, pose);
        }

        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(dir, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is not null && (Environment.GetEnvironmentVariable("ZZ_ONLY") is not { Length: > 0 } only || dir.Contains(only, StringComparison.Ordinal)))
            {
                Run(Path.GetFileName(dir), newest, years, pose);
            }
        }
    }

    private static readonly Goods[] Six = { Goods.Planks, Goods.CutStone, Goods.Clay, Goods.Bricks, Goods.RoofTiles, Goods.Slate };

    private static readonly (BuildingKind Kind, JobKind Trade)[] Four =
        { (BuildingKind.Sawpit, JobKind.Sawyer), (BuildingKind.MasonsYard, JobKind.Mason), (BuildingKind.ClayPit, JobKind.ClayDigger), (BuildingKind.Kiln, JobKind.Potter) };

    /// <summary>What the bar refuses for want of a material nobody makes — and every site in the ground waiting on such a good.</summary>
    private static string Gated(SimWorld world)
    {
        var gated = new List<string>();
        foreach (BuildingKind kind in Enum.GetValues<BuildingKind>())
        {
            if (world.BuildingsCatalog[kind] is not null && world.WhyNotYet(kind) is string why && why.Contains("nobody here makes it yet", StringComparison.Ordinal))
            {
                gated.Add(kind.ToString());
            }
        }

        // A site waiting on a material no standing workshop makes (the as-built rule, `materials.md §5.4`).
        int stranded = world.Workplaces.Count(w => w.Construction is { IsFinished: false } c && !ReferenceEquals(world.PricedForTheVillage(c.Recipe), c.Recipe));
        return $"gated [{string.Join(",", gated)}] strandedSites {stranded}";
    }

    private void Steps(string name, SimLoop loop, int years, bool pose)
    {
        SimWorld world = loop.World;
        int tpy = world.Config.TicksPerYear;
        _o.WriteLine($"ZZHF {name} Y{world.Clock.Year} alive {world.Villagers.Count(v => v.Alive)} homes {world.Households.Count(h => h.HasHome)} {Gated(world)}");
        if (pose)
        {
            Pose(name, world);
        }

        for (int y = 0; y < years; y++)
        {
            Year(name, loop, tpy);
        }
    }

    private void Pose(string name, SimWorld world)
    {
        world.SawpitLearned = world.MasonsYardLearned = world.KilnLearned = true;
        // ZZ_RAISE=0 raises none of the four; ZZ_ROOFS=0 asks no re-roof — to tell which part of the pose moved a village.
        string raise = Environment.GetEnvironmentVariable("ZZ_RAISE") ?? "";
        if (raise.StartsWith("kind:", StringComparison.Ordinal))
        {
            // A control: an older building raised the same way, to tell the fixture's placing from 7H's rules.
            Workplace other = FoodChainTests.RaiseA(world, Enum.Parse<BuildingKind>(raise[5..]));
            _o.WriteLine($"ZZHR {name} raised {other.Kind} (control) at {other.Tile}");
            raise = "0";
        }

        foreach ((BuildingKind kind, JobKind _) in Four.Where(f => raise.Length == 0 || (raise != "0" && raise.Contains(f.Kind.ToString(), StringComparison.Ordinal))))
        {
            try
            {
                Workplace hut = FoodChainTests.RaiseA(world, kind);
                _o.WriteLine($"ZZHR {name} raised {kind} at {hut.Tile}");
            }
            catch (Exception e)
            {
                _o.WriteLine($"ZZHR {name} could not raise {kind}: {e.GetType().Name} {e.Message.Split('\n')[0]}");
            }
        }

        // The limits a learned latch would have set (the pose skipped them): the data's starting limits.
        foreach (Goods g in Six)
        {
            if (world.StockLimits.For(g) is null && world.Config.StartingStockLimits.TryGetValue(world.GoodsCatalog.NameOf(g), out int limit))
            {
                world.StockLimits.Set(g, limit);
            }
        }

        // Three hearths re-roofed in slate, the builders to do it (the card's button).
        int asked = 0;
        foreach (Household h in world.Households.Where(h => h.HasHome && !h.HomeClosed).OrderBy(h => h.Id))
        {
            if (asked < 3 && Environment.GetEnvironmentVariable("ZZ_ROOFS") != "0" && world.FireSiteOf(h) is GridPos at && world.Reroof(at, BuildingKind.Home, Goods.Slate).Allowed)
            {
                asked++;
            }
        }

        _o.WriteLine($"ZZHR {name} reroofs asked {asked}");
    }

    private void Year(string name, SimLoop loop, int tpy)
    {
        SimWorld world = loop.World;
        int year = world.Clock.Year;
        int alive0 = world.Villagers.Count(v => v.Alive);
        int homes0 = world.Households.Count(h => h.HasHome);
        var made0 = Four.ToDictionary(f => f.Kind, f => world.Workplaces.Where(w => w.Kind == f.Trade).Sum(w => w.MadeEver.Values.Sum()));
        var livingAtStart = world.Villagers.Where(v => v.Alive).Select(v => v.Id).ToHashSet();
        for (int t = 0; t < tpy; t++)
        {
            loop.StepOnce();
        }

        foreach (Villager dead in world.Villagers.Where(v => !v.Alive && livingAtStart.Contains(v.Id)))
        {
            _o.WriteLine($"ZZHD {name} Y{year} {dead.Name} age {dead.AgeYears} died of {dead.CauseOfDeath}");
        }

        string made = string.Join(" ", Four.Select(f =>
            $"{f.Kind}:{world.Workplaces.Where(w => w.Kind == f.Trade).Sum(w => w.MadeEver.Values.Sum()) - made0[f.Kind]}"
            + $"/{world.Workplaces.Where(w => w.Kind == f.Trade && !w.IsSite).Sum(w => w.WorkerIds.Count)}h"));
        string held = string.Join(" ", Six.Select(g => $"{world.GoodsCatalog.NameOf(g).Replace(' ', '_')}={world.HeldAgainstItsLimit(g)}"));
        _o.WriteLine($"ZZHP {name} Y{year} learned saw/mason/kiln {(world.SawpitLearned ? 1 : 0)}{(world.MasonsYardLearned ? 1 : 0)}{(world.KilnLearned ? 1 : 0)} "
            + $"made {made} held {held} roofs {world.RoofsLaid.Count} reroofing {world.Workplaces.Count(w => w.Construction is { RoofsIn: not null })} "
            + $"church {(world.WhyNotYet(BuildingKind.Church) ?? "markable").Split('.')[0]} | {Gated(world)} "
            + $"alive {alive0}->{world.Villagers.Count(v => v.Alive)} homes {homes0}->{world.Households.Count(h => h.HasHome)} "
            + $"logs {world.InStores(Goods.Logs)} stone {world.InStores(Goods.Stone)} firewood {world.InStores(Goods.Firewood)} food {world.FoodHeldAnywhere()}");
    }

    private static int Quarried(SimWorld world) =>
        world.Workplaces.Where(w => w.Kind == JobKind.Quarrier).Sum(w => w.MadeEver.TryGetValue(Goods.Stone, out int n) ? n : 0);

    private static bool Watered(SimWorld world, Footprint f) => f.CoveredTiles().Any(world.IsWatered);

    private static int Standing(SimWorld world, JobKind kind) => world.Workplaces.Count(w => w.Kind == kind && !w.IsSite);

    private void Run(string name, string path, int years, bool pose)
    {
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZH0 {name} refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        int tpy = world.Config.TicksPerYear;
        var burnable = new List<(string Name, bool Hearth, bool Watered)>();
        foreach (Workplace w in world.Workplaces.Where(w => !w.IsSite && !w.Closed))
        {
            if (world.BuildingKindOf(w) is BuildingKind k && world.BuildingsCatalog[k] is { Burns: true } row)
            {
                burnable.Add((w.Name, row.KeepsAFire, Watered(world, w.Footprint)));
            }
        }

        int homes = world.Households.Count(h => h.HasHome && !h.HomeClosed);
        int wateredHomes = world.Households.Count(h => h.HasHome && !h.HomeClosed && world.HomeFootprintOf(h) is Footprint f && Watered(world, f));
        _o.WriteLine($"ZZH0 {name} Y{world.Clock.Year} {world.Clock.Season} alive {world.Villagers.Count(v => v.Alive)} households {homes} "
            + $"logsFelled {world.LogsEverFelled} stoneDug {world.StoneEverDug} quarried {Quarried(world)} bread {world.FoodEverProducedOf(Goods.Bread)} "
            + $"quarries {Standing(world, JobKind.Quarrier)} bakeries {Standing(world, JobKind.Baker)} "
            + $"church {(world.WhyNotYet(BuildingKind.Church) is null ? "known" : "-")}/{world.Workplaces.Count(w => w.Kind == JobKind.Priest && !w.IsSite)} "
            + $"greatLibrary {(world.GreatLibraryLearned ? "known" : "-")}/{world.Libraries.Count(l => l.Kind == BuildingKind.GreatLibrary)} "
            + $"fountain {(world.WhyNotYet(BuildingKind.Fountain) is null ? "known" : "-")} hall {(world.TownHall is null ? "-" : "stands")} "
            + $"logs {world.InStores(Goods.Logs)} stone {world.InStores(Goods.Stone)} firewood {world.InStores(Goods.Firewood)} "
            + $"homes {homes} homesWatered {wateredHomes} workplacesBurn {burnable.Count} hearths {burnable.Count(b => b.Hearth)} hearthsDry {burnable.Count(b => b.Hearth && !b.Watered)}");

        _o.WriteLine($"ZZHF {name} {Gated(world)}");
        if (pose)
        {
            Pose(name, world);
        }

        for (int y = 0; y < years; y++)
        {
            Year(name, loop, tpy);
        }
    }
}

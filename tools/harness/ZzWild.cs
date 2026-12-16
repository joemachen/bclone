using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ 7E's MEASUREMENT (`specs/wild-split.md §6`) — Joe's own villages read from his saves. Kept in tools/harness/, COPIED into
// tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVES=<folder of save folders, a COPY>  ZZ_YEARS=0  dotnet test ... -c Release --filter FullyQualifiedName~ZzWild
//
// Per village (its newest save): one ZZW0 line — year, alive, the valley's forest split into the deep wood (all eight
// neighbours wooded) and the wood's edge, the riverbank (open ground beside water) and the field margin (open ground beside a
// field). Per lodge a ZZWL line: its range (hunting_radius) and its walk reach (hunt_walk_tiles) by those four grounds, the
// hunt's worth today (forest share) and with the river (and the margins) counted. Per forager's hut a ZZWF line: its walk
// reach (gather_walk_tiles) by deep wood and edge. Then the hunters (skill ticks, mastered, years at the lodge) and who is on
// a plain diet. ZZ_YEARS > 0 steps on that many years and prints a ZZW line a year: food made by good, plain diets.
public sealed class ZzWild
{
    private readonly ITestOutputHelper _o;

    public ZzWild(ITestOutputHelper o) => _o = o;

    [Fact]
    public void ReadHisWoods()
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

    private enum Ground { None, Deep, Edge, Bank, Margin, Field }

    private static bool IsField(Terrain t) => t is Terrain.Field or Terrain.Sown or Terrain.Ripe;

    private static Ground GroundAt(SimWorld w, GridPos at)
    {
        if (!w.Map.Contains(at))
        {
            return Ground.None;
        }

        Terrain t = w.Map.TerrainAt(at);
        bool water = false, field = false, open = false;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                {
                    continue;
                }

                var n = new GridPos(at.X + dx, at.Y + dy);
                Terrain nt = w.Map.Contains(n) ? w.Map.TerrainAt(n) : Terrain.Grass;
                water |= nt == Terrain.Water;
                field |= IsField(nt);
                open |= nt != Terrain.Forest;
            }
        }

        if (t == Terrain.Forest)
        {
            return open ? Ground.Edge : Ground.Deep;
        }

        if (IsField(t))
        {
            return Ground.Field;
        }

        if (t is Terrain.Water or Terrain.Rock or Terrain.IronDeposit || w.StandsOn(at))
        {
            return Ground.None;
        }

        return water ? Ground.Bank : field ? Ground.Margin : Ground.None;
    }

    private static int[] Count(SimWorld w, GridPos centre, int reach)
    {
        var c = new int[6];
        for (int dy = -reach; dy <= reach; dy++)
        {
            int span = reach - Math.Abs(dy);
            for (int dx = -span; dx <= span; dx++)
            {
                c[(int)GroundAt(w, new GridPos(centre.X + dx, centre.Y + dy))]++;
            }
        }

        return c;
    }

    private static string Plain(SimWorld world) =>
        string.Join(' ', world.Villagers.Where(v => v.Alive && v.PlainSeasons >= world.Config.HealthPlainDietSeasons)
            .GroupBy(v => v.PlainOn).OrderBy(g => g.Key).Select(g => $"{g.Key}={g.Count()}"));

    private void Run(string name, string path, int years)
    {
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZW0 {name} refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        int tpy = world.Config.TicksPerYear;
        var valley = new int[6];
        int forest = 0;
        for (int y = world.Map.MinY; y < world.Map.MinY + world.Map.Height; y++)
        {
            for (int x = world.Map.MinX; x < world.Map.MinX + world.Map.Width; x++)
            {
                var at = new GridPos(x, y);
                valley[(int)GroundAt(world, at)]++;
                forest += world.Map.TerrainAt(at) == Terrain.Forest ? 1 : 0;
            }
        }

        string lifetime = string.Join(' ', Enum.GetValues<Goods>().Where(g => world.FoodEverProducedOf(g) > 0)
            .Select(g => $"{g}={world.FoodEverProducedOf(g)}"));
        _o.WriteLine($"ZZW0 {name} Y{world.Clock.Year} {world.Clock.Season} alive {world.Villagers.Count(v => v.Alive)} forest {forest} " +
            $"deep {valley[1]} edge {valley[2]} bank {valley[3]} margin {valley[4]} field {valley[5]} plain [{Plain(world)}] lifetime {lifetime}");

        int range = world.BuildingsCatalog[BuildingKind.HunterLodge]?.HuntingRadius ?? 0;
        int ring = 2 * range * (range + 1) + 1;
        int walk = Math.Min(world.Config.HuntWalkTiles, range);
        foreach (Workplace lodge in world.Workplaces.Where(p => p.Kind == JobKind.Hunter && !p.IsSite))
        {
            int[] r = Count(world, lodge.Tile, range);
            int[] k = Count(world, lodge.Tile, walk);
            int today = world.Config.MeatYield * (r[1] + r[2]) / ring;
            int withBank = world.Config.MeatYield * (r[1] + r[2] + r[3]) / ring;
            int withAll = world.Config.MeatYield * (r[1] + r[2] + r[3] + r[4]) / ring;
            int walkAll = k[1] + k[2] + k[3] + k[4];
            _o.WriteLine($"ZZWL {name} {lodge.Name} range {ring} deep {r[1]} edge {r[2]} bank {r[3]} margin {r[4]} field {r[5]} | hunt today {today} +bank {withBank} +margin {withAll} " +
                $"| walk {walk}: deep {k[1]} edge {k[2]} bank {k[3]} margin {k[4]} field {k[5]} (of {walkAll}) seated {lodge.WorkerIds.Count}");
        }

        // ⭐ After the build: the sim's own reading (`SimWorld.WildGroundAt`, where a wooded tile by the water is the bank too) and
        // the cards' sentences, so the numbers in the spec are the game's and not this harness's copy of the rule.
        foreach (Workplace lodge in world.Workplaces.Where(p => p.Kind == JobKind.Hunter && !p.IsSite))
        {
            var g = new int[5];
            for (int dy = -walk; dy <= walk; dy++)
            {
                int span = walk - Math.Abs(dy);
                for (int dx = -span; dx <= span; dx++)
                {
                    var at = new GridPos(lodge.Tile.X + dx, lodge.Tile.Y + dy);
                    if (!world.StandsOn(at))
                    {
                        g[(int)world.WildGroundAt(at)]++;
                    }
                }
            }

            _o.WriteLine($"ZZWG {name} {lodge.Name} walk deep {g[1]} edge {g[2]} bank {g[3]} fields {g[4]} traps {world.TrapsKnown} | {world.SayTheGame(lodge)}");
        }

        foreach (Workplace hut in world.Workplaces.Where(p => p.Kind == JobKind.Forager && !p.IsSite))
        {
            _o.WriteLine($"ZZWS {name} {hut.Name} | {world.SayTheForage(hut)}");
        }

        foreach (Workplace hut in world.Workplaces.Where(p => p.Kind == JobKind.Forager && !p.IsSite))
        {
            int reach = Math.Min(world.Config.GatherWalkTiles, hut.GatheringRadius);
            int[] k = Count(world, hut.Tile, reach);
            int[] r = Count(world, hut.Tile, hut.GatheringRadius);
            _o.WriteLine($"ZZWF {name} {hut.Name} walk {reach}: deep {k[1]} edge {k[2]} | ring {hut.GatheringRadius}: deep {r[1]} edge {r[2]} yield {world.GatherYieldAt(hut)}");
        }

        const int hunterSkill = 13; // the hunter's skill row (tracking's)
        foreach (Villager v in world.Villagers.Where(v => v.Alive && v.FindProgressIn(hunterSkill) is not null))
        {
            SkillProgress p = v.FindProgressIn(hunterSkill)!;
            bool hunts = world.Workplaces.FirstOrDefault(w => w.Id == v.WorkplaceId)?.Kind == JobKind.Hunter;
            _o.WriteLine($"ZZWH {name} {v.Name} age {v.AgeYears} ticks {p.Ticks} years {p.Ticks / (double)tpy:F1} mastered {p.Mastered} job {(hunts ? "hunter" : "other")}");
        }

        for (int y = 0; y < years; y++)
        {
            var madeBefore = Enum.GetValues<Goods>().ToDictionary(g => g, g => world.FoodEverProducedOf(g));
            int year = world.Clock.Year;
            for (int t = 0; t < tpy; t++)
            {
                loop.StepOnce();
            }

            string made = string.Join(' ', Enum.GetValues<Goods>().Where(g => world.FoodEverProducedOf(g) > madeBefore[g])
                .Select(g => $"{g}={world.FoodEverProducedOf(g) - madeBefore[g]}"));
            _o.WriteLine($"ZZW {name} Y{year} alive {world.Villagers.Count(v => v.Alive)} made {made} plain [{Plain(world)}]");
        }
    }
}

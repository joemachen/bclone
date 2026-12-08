using System.Reflection;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ W11's MEASUREMENT (`specs/caravan.md §8`) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED
// from there (D420). On the newest save of each folder under ZZ_SAVES (a COPY of his saves) whose town hall stands, never
// stepped: the edge the one cost field reaches the hall's doorstep from most cheaply (`EdgeNearest`, the band's rule), that
// route's length, cost and days at a walker's pace, what it crosses (trees, saplings, fields, path already worn or packed,
// paving); and, over every passable edge tile, the cheapest route with the fewest trees within 125 % of the cheapest cost — the
// "keep to open ground by choice of edge" reading of S2. One ZZC line a save.
//   cp tools/harness/ZzCaravan.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzCaravan --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzCaravan.cs
public sealed class ZzCaravan
{
    private readonly ITestOutputHelper _o;

    public ZzCaravan(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Read()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        MethodInfo openPost = typeof(SimWorld).GetMethod("TheOpenPost", BindingFlags.NonPublic | BindingFlags.Instance)!;
        foreach (string dir in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.Ordinal))
        {
            string[] saves = Directory.GetFiles(dir, "*.save");
            if (saves.Length == 0)
            {
                continue;
            }

            string newest = saves.OrderByDescending(File.GetLastWriteTimeUtc).First();
            SaveOpened opened;
            try
            {
                opened = SaveFile.Open(newest, ShippedConfig.Load());
            }
            catch (Exception e)
            {
                _o.WriteLine($"ZZX {Path.GetFileName(dir)} threw {e.GetType().Name}");
                continue;
            }

            if (opened.Loop is not SimLoop loop)
            {
                _o.WriteLine($"ZZX {Path.GetFileName(dir)} refused");
                continue;
            }

            SimWorld w = loop.World;
            if (w.TownHall is not TownHall hall)
            {
                _o.WriteLine($"ZZN {Path.GetFileName(dir)} y{w.Clock.Year} no-hall workshop={w.WorkshopLearned}");
                continue;
            }

            GridPos goal = w.DoorOf(hall)?.Doorstep ?? hall.Tile;
            bool post = openPost.Invoke(w, null) is not null;
            if (w.EdgeNearest(goal) is not GridPos edge)
            {
                _o.WriteLine($"ZZC {Path.GetFileName(dir)} y{w.Clock.Year} unreachable");
                continue;
            }

            Crossing best = Walk(w, edge, goal);

            // Every passable edge tile: the fewest trees within 125 % of the cheapest cost.
            Crossing? open = null;
            int maxX = w.Map.MinX + w.Map.Width - 1, maxY = w.Map.MinY + w.Map.Height - 1;
            var edges = new List<GridPos>();
            for (int x = w.Map.MinX; x <= maxX; x++)
            {
                edges.Add(new GridPos(x, w.Map.MinY));
                edges.Add(new GridPos(x, maxY));
            }

            for (int y = w.Map.MinY + 1; y < maxY; y++)
            {
                edges.Add(new GridPos(w.Map.MinX, y));
                edges.Add(new GridPos(maxX, y));
            }

            foreach (GridPos e in edges)
            {
                if (!TerrainRules.IsPassable(w.Map.TerrainAt(e)))
                {
                    continue;
                }

                int cost = w.TravelCost.Cost(e, goal);
                if (cost == TravelCostField.Unreachable || cost * 4 > best.Cost * 5)
                {
                    continue;
                }

                Crossing c = Walk(w, e, goal);
                if (open is null || c.Trees < open.Value.Trees || (c.Trees == open.Value.Trees && c.Cost < open.Value.Cost))
                {
                    open = c;
                }
            }

            string side = edge.Y == w.Map.MinY ? "N" : edge.Y == maxY ? "S" : edge.X == w.Map.MinX ? "W" : "E";
            _o.WriteLine(
                $"ZZC {Path.GetFileName(dir)} y{w.Clock.Year} pop{w.Villagers.Count(v => v.Alive)} post={post} workshop={w.WorkshopLearned} "
                + $"side={side} {best} | open: {open}");
        }
    }

    // ZZ_SEEDS=n: n fresh valleys (seeds 1..n), never stepped — the founding site's centre standing in for the hall, which is
    // raised near it: the cheapest edge's route and what it crosses, before any village clears a tree. One ZZV line a seed.
    [Fact]
    public void Valleys()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SEEDS") is not string n)
        {
            return;
        }

        for (ulong seed = 1; seed <= ulong.Parse(n); seed++)
        {
            SimLoop loop = SimFactory.CreatePhase0(ShippedConfig.Load(), new Kith.Sim.Logging.InMemoryLogSink(), seed);
            SimWorld w = loop.World;
            GridPos goal = Point.CentreOf(w.Map.FoundingSite).ToTile();
            if (w.EdgeNearest(goal) is not GridPos edge)
            {
                _o.WriteLine($"ZZV {seed} unreachable");
                continue;
            }

            int maxY = w.Map.MinY + w.Map.Height - 1;
            string side = edge.Y == w.Map.MinY ? "N" : edge.Y == maxY ? "S" : edge.X == w.Map.MinX ? "W" : "E";
            _o.WriteLine($"ZZV {seed} {w.Map.Width}x{w.Map.Height} side={side} {Walk(w, edge, goal)}");
        }
    }

    private static Crossing Walk(SimWorld w, GridPos from, GridPos to)
    {
        List<GridPos> route = w.TravelCost.RouteFrom(from, to);
        int cost = 0, trees = 0, saplings = 0, fields = 0, worn = 0, packed = 0, paved = 0;
        foreach (GridPos t in route)
        {
            cost += w.TravelCost.CostToEnter(t);
            Terrain here = w.Map.TerrainAt(t);
            trees += here == Terrain.Forest ? 1 : 0;
            saplings += here == Terrain.Sapling ? 1 : 0;
            fields += here == Terrain.Field ? 1 : 0;
            byte cls = w.Paths.ClassAt(t);
            worn += cls == 1 ? 1 : 0;
            packed += cls == 2 ? 1 : 0;
            paved += w.Paths.PavedAt(t) != 0 ? 1 : 0;
        }

        return new Crossing(route.Count, cost, trees, saplings, fields, worn, packed, paved);
    }

    private readonly record struct Crossing(int Tiles, int Cost, int Trees, int Saplings, int Fields, int Worn, int Packed, int Paved)
    {
        public override string ToString() =>
            $"tiles={Tiles} cost={Cost} days={(Cost + 39) / 40} trees={Trees} saplings={Saplings} fields={Fields} worn={Worn} packed={Packed} paved={Paved}";
    }
}

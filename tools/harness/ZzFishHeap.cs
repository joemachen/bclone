using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE FISH HEAP NOBODY CARRIES (Joe's Ravenscar queue, item 5) — read from a COPY of his save. Kept in tools/harness/, COPIED
// into tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVE=<a .save file, a COPY made with cp -rp>  ZZ_X=-9 ZZ_Y=11  ZZ_DAYS=40  dotnet test ... --filter FullyQualifiedName~ZzFishHeap
//
// ZZ0  — the village: year, every fish heap, every fishing hut (tile, footprint's terrain, store, fishers), the stores that would take
//        fish (room, settings), the fish limit and what is held against it, and WhyItLiesOnTheGround(fish).
// ZZD  — every tick the heap at (ZZ_X, ZZ_Y) grows or shrinks: by how much, and who stood on the tile, in what state, holding what.
// ZZN  — the day's sum.
public sealed class ZzFishHeap
{
    private readonly ITestOutputHelper _o;

    public ZzFishHeap(ITestOutputHelper o) => _o = o;

    [Fact]
    public void ReadTheHeap()
    {
        string path = Environment.GetEnvironmentVariable("ZZ_SAVE") ?? throw new InvalidOperationException("ZZ_SAVE is a .save file.");
        var at = new GridPos(Int("ZZ_X", -9), Int("ZZ_Y", 11));
        int days = Int("ZZ_DAYS", 40);
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZ0 refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        Describe(world, at);

        int perDay = world.Config.TicksPerDay;
        int lines = 0;
        for (int d = 0; d < days; d++)
        {
            int dayIn = 0, dayOut = 0;
            for (int t = 0; t < perDay; t++)
            {
                int before = world.GroundStackAt(at, Goods.Fish);
                var was = world.Villagers.Where(v => v.Alive).ToDictionary(v => v.Id, v => (v.State, v.Tile, Fish: v.Carried[Goods.Fish]));
                loop.StepOnce();
                int after = world.GroundStackAt(at, Goods.Fish);
                if (after == before)
                {
                    continue;
                }

                if (after > before)
                {
                    dayIn += after - before;
                }
                else
                {
                    dayOut += before - after;
                }

                if (lines++ < 120)
                {
                    IEnumerable<string> who = world.Villagers.Where(v => v.Alive && was.ContainsKey(v.Id)
                            && (was[v.Id].Tile == at || v.Tile == at || was[v.Id].Fish != v.Carried[Goods.Fish]))
                        .Select(v => $"{v.Name}[{JobOf(world, v)}] {was[v.Id].State}->{v.State} fish {was[v.Id].Fish}->{v.Carried[Goods.Fish]} at {was[v.Id].Tile}->{v.Tile}");
                    _o.WriteLine($"ZZD {world.Clock} {before}->{after} | {string.Join(" ; ", who)}");
                }
            }

            _o.WriteLine($"ZZN day {d} {world.Clock} heap {world.GroundStackAt(at, Goods.Fish)} in {dayIn} out {dayOut} | fish on the ground {world.OnTheGround(Goods.Fish)} in stores {world.InStores(Goods.Fish)}");
        }

        Describe(world, at);
    }

    private void Describe(SimWorld world, GridPos at)
    {
        _o.WriteLine($"ZZ0 {world.Clock} alive {world.Villagers.Count(v => v.Alive)} heap at {at}: {world.GroundStackAt(at, Goods.Fish)}; "
            + $"fish on the ground {world.OnTheGround(Goods.Fish)}, in stores {world.InStores(Goods.Fish)}, held against its limit {world.HeldAgainstItsLimit(Goods.Fish)}, "
            + $"limit {world.StockLimits.For(Goods.Fish)?.ToString() ?? "none"}, wants more {world.WantsMoreOf(Goods.Fish)}; why: {world.WhyItLiesOnTheGround(Goods.Fish)}");
        foreach (GroundStack s in world.GroundStacks.Where(s => s.Goods == Goods.Fish))
        {
            _o.WriteLine($"ZZ0   fish heap {s.Position} {s.Amount}");
        }

        foreach (GroundStack s in world.GroundStacks.Where(s => s.Position == at))
        {
            _o.WriteLine($"ZZ0   on the tile: {s.Goods} {s.Amount}");
        }

        foreach (Workplace w in world.Workplaces.Where(w => w.Kind == JobKind.Fisher))
        {
            List<GridPos> tiles = w.Footprint.CoveredTiles();
            List<GridPos> reached = w.Footprint.ReachedTiles();
            _o.WriteLine($"ZZ0   hut {w.Id} at point {w.Position} reaches [{string.Join(" ", reached.Select(t => $"{t}:{world.Map.TerrainAt(t)}"))}]");
            _o.WriteLine($"ZZ0   hut {w.Id} {w.Name} tile {w.Tile} site {w.IsSite} closed {w.Closed} fishers {w.WorkerIds.Count}/{w.Places} store fish {w.Store[Goods.Fish]} "
                + $"footprint [{string.Join(" ", tiles.Select(t => $"{t}:{world.Map.TerrainAt(t)}"))}] covers heap {w.Footprint.Covers(at)}");
            foreach (int id in w.WorkerIds)
            {
                Villager v = world.Villagers.First(x => x.Id == id);
                _o.WriteLine($"ZZ0     fisher {v.Name} {v.State} at {v.Tile} fish {v.Carried[Goods.Fish]}");
            }
        }

        foreach (StoreBuilding s in world.StoreBuildings.Where(s => s.CanEverHold(Goods.Fish)))
        {
            _o.WriteLine($"ZZ0   store {s.Id} {s.Kind} at {s.Position} closed {s.Closed} accepts {s.Accepts(Goods.Fish)} room {s.HasRoomFor(Goods.Fish)} fish {s.Store[Goods.Fish]} room {s.RoomFor(Goods.Fish)} keeps {s.KeepsUpTo(Goods.Fish)}");
        }

        foreach (Villager v in world.Villagers.Where(v => v.Alive && v.Carried[Goods.Fish] > 0))
        {
            _o.WriteLine($"ZZ0   carrying fish: {v.Name}[{JobOf(world, v)}] {v.State} at {v.Tile} {v.Carried[Goods.Fish]}");
        }
    }

    private static string JobOf(SimWorld world, Villager v) =>
        world.Workplaces.FirstOrDefault(w => w.Id == v.WorkplaceId)?.Kind.ToString() ?? "none";

    private static int Int(string name, int otherwise) =>
        int.Parse(Environment.GetEnvironmentVariable(name) ?? otherwise.ToString(System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);
}

using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ 7F's MEASUREMENT (`specs/farmyard.md §6`) — Joe's own villages read from his saves. Kept in tools/harness/, COPIED into
// tests/Kith.Sim.Tests/ to run and DELETED from there before any commit.
//
//   ZZ_SAVES=<folder of save folders, a COPY>  ZZ_YEARS=0  dotnet test ... -c Release --filter FullyQualifiedName~ZzFarmyard
//
// Per village (its newest save): one ZZF0 line — year, alive, the valley's land by slope (flat, gentle, steep) and its woods. Per
// barn a ZZFB line: its kind and head, its pasture's tiles by ground (wooded, steep, gentle), its hay, who is seated, and within
// `ZZ_REACH` (default 12) tiles of it the wooded and the steep land a pasture could take. Then the herdsmen (ZZFH: years on the
// task, mastered) and what the region's neighbours keep (ZZFN). ZZ_YEARS > 0 steps on and prints a ZZF line a year: food made by
// good, each barn's head. ⭐ Since D1249, ZZ_POSE=<animal id> re-picks every standing barn to that kind with 4 head (as if a boat
// had sold them) before stepping, and ZZ_YEARS prints each barn's head at every season's end (ZZFS) — 7F on his own ground.
// ⭐ Since D1251 (the pig stall): ZZ_FINE prints the ZZFS line sixteen times a year rather than four; ZZ_TRACE=<year index>
// prints a ZZFT line at every change in a barn herdsman's state through that year's autumn and winter — the head, the cull's two
// questions, the barn's pork, hides, hay and room, whether laborers may carry it and how many are, and what every laborer is doing;
// with ZZ_TRACE_YEAR set as well, one ZZFT a day the whole year instead. ⚠️ "Its newest save" is by the file's time: copy the
// folder with `cp -rp` (D1251) — a plain `cp -r` stamps every autosave alike and the harness loads whichever, so two runs that
// should agree start in different years.
public sealed class ZzFarmyard
{
    private readonly ITestOutputHelper _o;

    public ZzFarmyard(ITestOutputHelper o) => _o = o;

    [Fact]
    public void ReadHisFarmyards()
    {
        string root = Environment.GetEnvironmentVariable("ZZ_SAVES") ?? throw new InvalidOperationException("ZZ_SAVES is a folder of save folders.");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        int reach = int.Parse(Environment.GetEnvironmentVariable("ZZ_REACH") ?? "12", System.Globalization.CultureInfo.InvariantCulture);
        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(dir, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is not null)
            {
                Run(Path.GetFileName(dir), newest, years, reach);
            }
        }
    }

    private static bool IsLand(Terrain t) => t is Terrain.Grass or Terrain.Forest or Terrain.Sapling;

    private void Run(string name, string path, int years, int reach)
    {
        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        if (opened.Loop is null)
        {
            _o.WriteLine($"ZZF0 {name} refused {opened.Refusal} {opened.Detail}");
            return;
        }

        SimLoop loop = opened.Loop;
        SimWorld world = loop.World;
        int tpy = world.Config.TicksPerYear;
        var bySlope = new int[3];
        int wooded = 0;
        for (int y = world.Map.MinY; y < world.Map.MinY + world.Map.Height; y++)
        {
            for (int x = world.Map.MinX; x < world.Map.MinX + world.Map.Width; x++)
            {
                var at = new GridPos(x, y);
                Terrain t = world.Map.TerrainAt(at);
                if (!IsLand(t))
                {
                    continue;
                }

                bySlope[(int)world.SlopeAt(at)]++;
                wooded += t == Terrain.Forest ? 1 : 0;
            }
        }

        int homes = world.Households.Count(h => h.HasHome);
        _o.WriteLine($"ZZF0 {name} Y{world.Clock.Year} {world.Clock.Season} alive {world.Villagers.Count(v => v.Alive)} homes {homes} land flat {bySlope[0]} gentle {bySlope[1]} steep {bySlope[2]} wooded {wooded} " +
            $"posts {world.StoreBuildings.Count(s => s.Kind == StoreKind.TradingPost)}");

        foreach (Workplace barn in world.Workplaces.Where(p => p.Kind == JobKind.Herdsman))
        {
            IReadOnlyList<int> owned = world.Zones.WorkGroundOf(barn.Id);
            int pWood = 0, pSteep = 0, pGentle = 0;
            foreach (int i in owned)
            {
                GridPos at = world.Zones.PositionOf(i);
                pWood += world.Map.TerrainAt(at) == Terrain.Forest ? 1 : 0;
                pSteep += world.SlopeAt(at) == Slope.Steep ? 1 : 0;
                pGentle += world.SlopeAt(at) == Slope.Gentle ? 1 : 0;
            }

            int nWood = 0, nSteep = 0, nSteepWood = 0;
            for (int dy = -reach; dy <= reach; dy++)
            {
                for (int dx = -reach; dx <= reach; dx++)
                {
                    var at = new GridPos(barn.Tile.X + dx, barn.Tile.Y + dy);
                    if (!world.Map.Contains(at) || !IsLand(world.Map.TerrainAt(at)) || world.StandsOn(at))
                    {
                        continue;
                    }

                    bool wood = world.Map.TerrainAt(at) == Terrain.Forest;
                    bool steep = world.SlopeAt(at) == Slope.Steep;
                    nWood += wood ? 1 : 0;
                    nSteep += steep ? 1 : 0;
                    nSteepWood += wood && steep ? 1 : 0;
                }
            }

            _o.WriteLine($"ZZFB {name} {barn.Name} site {barn.IsSite} kind {barn.HerdKind?.ToString() ?? "-"} head {barn.HerdHead} pasture {owned.Count} (wooded {pWood} steep {pSteep} gentle {pGentle}) " +
                $"holds {world.PastureFor(barn)} hay {world.HayHeldFor(barn)} seated {barn.WorkerIds.Count} | within {reach}: wooded {nWood} steep {nSteep} steep-wooded {nSteepWood}");
        }

        const int herding = 17; // the herdsman's skill row (good hay's)
        foreach (Villager v in world.Villagers.Where(v => v.Alive && v.FindProgressIn(herding) is not null))
        {
            SkillProgress p = v.FindProgressIn(herding)!;
            bool herds = world.Workplaces.FirstOrDefault(w => w.Id == v.WorkplaceId)?.Kind == JobKind.Herdsman;
            _o.WriteLine($"ZZFH {name} {v.Name} age {v.AgeYears} years {p.Ticks / (double)tpy:F1} mastered {p.Mastered} job {(herds ? "herdsman" : "other")}");
        }

        for (int n = 0; n < world.NeighbourStocks.Count; n++)
        {
            NeighbourStock s = world.NeighbourStocks[n];
            string herds = string.Join(' ', Enumerable.Range(0, world.Config.Animals.Count).Select(k => $"{world.Config.Animals[k].Name}={s.HeadOf(k)}"));
            _o.WriteLine($"ZZFN {name} neighbour {n} {herds}");
        }

        string? pose = Environment.GetEnvironmentVariable("ZZ_POSE");
        if (!string.IsNullOrEmpty(pose))
        {
            int kind = int.Parse(pose, System.Globalization.CultureInfo.InvariantCulture);
            foreach (Workplace barn in world.Workplaces.Where(p => p.Kind == JobKind.Herdsman && !p.IsSite))
            {
                barn.HerdHead = 0;
                bool picked = world.SetHerdKind(barn, kind).Allowed;
                barn.HerdHead = 4;
                _o.WriteLine($"ZZFP {name} {barn.Name} posed {world.Config.Animals[kind].Plural} {picked} holds {world.PastureFor(barn)} winter stock {world.WinterStock(barn)} hay wanted {world.WinterHayWanted(barn)}");
            }
        }

        var traced = new Dictionary<int, string>();
        for (int y = 0; y < years; y++)
        {
            var madeBefore = Enum.GetValues<Goods>().ToDictionary(g => g, g => world.FoodEverProducedOf(g));
            int year = world.Clock.Year;
            for (int t = 0; t < tpy; t++)
            {
                loop.StepOnce();
                // ⭐ ZZ_TRACE=<year index>: from that year's autumn to its winter's end, every change in a barn
                // herdsman's state — the tick, the day, the state, the head, the work left, and the cull's two questions.
                if (Environment.GetEnvironmentVariable("ZZ_TRACE") is string tr && int.Parse(tr, System.Globalization.CultureInfo.InvariantCulture) == y
                    && (world.Clock.IsWinter || world.Clock.Season == Season.Fall || Environment.GetEnvironmentVariable("ZZ_TRACE_YEAR") is not null))
                {
                    foreach (Workplace b in world.Workplaces.Where(p => p.Kind == JobKind.Herdsman && !p.IsSite && p.WorkerIds.Count > 0))
                    {
                        Villager h = world.Villagers.First(v => v.Id == b.WorkerIds[0]);
                        string now = Environment.GetEnvironmentVariable("ZZ_TRACE_YEAR") is not null
                            ? $"day {world.Clock.Season} {world.Clock.DayOfSeason} x{b.HerdHead}"
                            : $"{h.State} x{b.HerdHead} owed {world.CullIsOwed(b)} room {world.RoomForTheCull(b)}";
                        if (!traced.TryGetValue(b.Id, out string? was) || was != now)
                        {
                            traced[b.Id] = now;
                            _o.WriteLine($"ZZFT {name} t{world.Clock.Tick} {world.Clock.Season} d{world.Clock.DayOfSeason} {b.Name}: {now} left {h.ActionTicksRemaining} at {h.Tile} barn {b.Position} cold {h.Cold} '{h.WorkNote}'{$" | pork {b.Store[Goods.Pork]} hides {b.Store[Goods.Leather]} hay {b.Store[Goods.Hay]} free {b.Store.FreeSpace} swollen {world.BufferIsSwollen(b)} worth {world.GoodWorthClearing(b)} carriers {world.CarriersAt(b.Tile)}/{world.CarriersAllowedAt(b)} | laborers {string.Join(",", world.Villagers.Where(v => v.Alive && v.IsLaborer).GroupBy(v => v.State).Select(g => $"{g.Key}:{g.Count()}"))}")}");
                        }
                    }
                }
                if (!string.IsNullOrEmpty(pose) && (t + 1) % (tpy / (years > 0 && Environment.GetEnvironmentVariable("ZZ_FINE") is not null ? 16 : 4)) == 0)
                {
                    _o.WriteLine($"ZZFS {name} Y{year} {world.Clock.Season} " + string.Join(' ', world.Workplaces.Where(p => p.Kind == JobKind.Herdsman && !p.IsSite)
                        .Select(b => $"{b.Name}:x{b.HerdHead} hay {world.HayHeldFor(b)} seated {b.WorkerIds.Count} {(b.WorkerIds.Count > 0 ? world.Villagers.First(v => v.Id == b.WorkerIds[0]) is Villager h ? $"[{h.State} can {h.CanWork} '{h.WorkNote}']" : "" : "")} free {b.Store.FreeSpace} owed {world.CullIsOwed(b)} room {world.RoomForTheCull(b)} meat row {world.HeldAgainstItsLimit(Goods.Meat)}/{world.StockLimits.For(Goods.Meat)} | {world.SayTheHerd(b)}")));
                }
            }

            string made = string.Join(' ', Enum.GetValues<Goods>().Where(g => world.FoodEverProducedOf(g) > madeBefore[g])
                .Select(g => $"{g}={world.FoodEverProducedOf(g) - madeBefore[g]}"));
            string barns = string.Join(' ', world.Workplaces.Where(p => p.Kind == JobKind.Herdsman && !p.IsSite)
                .Select(b => $"{b.Name}:{b.HerdKind?.ToString() ?? "-"}x{b.HerdHead}"));
            _o.WriteLine($"ZZF {name} Y{year} alive {world.Villagers.Count(v => v.Alive)} made {made} barns {barns}");
        }
    }
}

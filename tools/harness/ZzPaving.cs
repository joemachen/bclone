using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1026's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). `specs/paving.md` (W9): what paving would do to Joe's lived-in villages, and what the real code does.
//
// ZZ_STATIC=1 — no stepping. One ZZS line a save: the year, people, worn and packed path tiles, how many of them the brush would
//   take (open ground, nothing standing), whether a quarry stands (gravel) and a master builder lives (cobble), the stone held,
//   whether anyone builds.
// ZZ_ARM — stepped ZZ_YEARS (5) from the load, one ZZP line a save:
//   base    — as built;
//   gravel  — POSED: every packed tile the brush would take is gravel at once, free (the most the stone could give);
//   cobble  — the same, cobbled;
//   real    — ⭐ THE GAME'S OWN PAVING: every packed tile the brush would take is staked as gravel through `PaintPaving` (only if a
//             quarry stands — else the line says locked), and the sim is left to it: the day's gathering, the builders, the stone.
//   Measured: alive, starved, cold, dead, the share of living villager-ticks spent walking a leg (ZzHeights' measure), and for
//   real the tiles laid, the stretches still open and the stone in stores.
//
//   OnSaves — ZZ_SAVES (COPIES of Joe's saves); the newest of each folder; lived-in only (Year 2+, 5 people+). ZZ_SHARD=k/n.
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzPaving --logger "console;verbosity=detailed"`; delete.
public sealed class ZzPaving
{
    private readonly ITestOutputHelper _o;

    public ZzPaving(ITestOutputHelper o) => _o = o;

    private static string Arm => Environment.GetEnvironmentVariable("ZZ_ARM") ?? "base";
    private static int Env(string name, int fallback) => int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : fallback;

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder, string file)
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is null || file == "none") { return; }
        SaveOpened opened;
        try { opened = SaveFile.Open(file, ShippedConfig.Load()); }
        catch (Exception e) { _o.WriteLine($"ZZP {folder} {e.GetType().Name}"); return; }
        if (opened.Loop is null) { _o.WriteLine($"ZZP {folder} refused"); return; }
        SimWorld w = opened.Loop.World;
        if (w.Clock.Year < 2 || w.Population < 5) { return; }
        string label = folder.Replace(' ', '_');

        if (Environment.GetEnvironmentVariable("ZZ_STATIC") == "1")
        {
            Static(label, w);
            return;
        }

        Step(label, opened.Loop);
    }

    /// <summary>The packed tiles the brush would take for this grade — what a player paving the village's main lanes would stake.</summary>
    private static List<GridPos> Pavable(SimWorld w, byte grade)
    {
        var tiles = new List<GridPos>();
        for (int i = 0; i < w.Paths.Tiles.Count; i++)
        {
            GridPos t = w.Paths.PositionOf(i);
            if (w.Paths.PriceClassAt(i) == 2 && w.WhyNotPaved(t, grade) is null) { tiles.Add(t); }
        }

        return tiles;
    }

    private void Static(string label, SimWorld w)
    {
        int worn = 0, packed = 0;
        for (int i = 0; i < w.Paths.Tiles.Count; i++)
        {
            worn += w.Paths.PriceClassAt(i) == 1 ? 1 : 0;
            packed += w.Paths.PriceClassAt(i) == 2 ? 1 : 0;
        }

        int pavable = Pavable(w, PathWear.Gravel).Count;
        int anyWorn = 0;
        for (int i = 0; i < w.Paths.Tiles.Count; i++)
        {
            anyWorn += w.Paths.PriceClassAt(i) >= 1 && w.WhyNotPaved(w.Paths.PositionOf(i), PathWear.Gravel) is null ? 1 : 0;
        }

        _o.WriteLine($"ZZS {label} Y{w.Clock.Year} pop {w.Population} worn {worn} packed {packed} pavablePacked {pavable} pavableWorn {anyWorn} "
            + $"quarry {(w.GravelKnown ? 1 : 0)} master {(w.HasAMasterBuilder() ? 1 : 0)} stone {w.InStores(Goods.Stone)} "
            + $"builders {w.Workplaces.Where(x => x.Kind == JobKind.Builder && x.Construction is null).Sum(x => x.WorkerIds.Count)} gravelStone {pavable * w.Config.GravelRoadStonePerTile} "
            + $"cobbleStone {pavable * w.Config.CobbledRoadStonePerTile}");
    }

    private void Step(string label, SimLoop loop)
    {
        SimWorld w = loop.World;
        int years = Env("ZZ_YEARS", 5);
        int alive0 = w.Population, stone0 = w.InStores(Goods.Stone);
        var dead0 = w.Villagers.Where(v => !v.Alive || v.State == VillagerState.Left).Select(v => v.Id).ToHashSet();
        int posed = 0;
        string note = "-";
        if (Arm is "gravel" or "cobble")
        {
            byte grade = Arm == "cobble" ? PathWear.Cobble : PathWear.Gravel;
            foreach (GridPos t in Pavable(w, grade)) { w.Paths.Pave(t, grade); posed++; }
            w.Paths.HandPavingToTheRoutes();
        }
        else if (Arm == "real")
        {
            if (!w.GravelKnown) { note = "locked"; }
            else
            {
                foreach (GridPos t in Pavable(w, PathWear.Gravel))
                {
                    posed += w.PaintPaving(t, BuildingKind.GravelRoad).Allowed ? 1 : 0;
                }
            }
        }

        long walking = 0, living = 0;
        int allLaidDay = -1, stoneLow = int.MaxValue;
        for (int t = 0; t < w.Config.TicksPerYear * years; t++)
        {
            loop.StepOnce();
            foreach (Villager v in w.Villagers)
            {
                if (!v.Alive) { continue; }
                living++;
                walking += v.LegTicks > Fixed.Zero ? 1 : 0;
            }

            if (Arm == "real" && posed > 0)
            {
                stoneLow = Math.Min(stoneLow, w.InStores(Goods.Stone));
                if (allLaidDay < 0 && w.Paths.StakedTiles == 0) { allLaidDay = t / w.Config.TicksPerDay; }
            }
        }

        var died = w.Villagers.Where(v => !v.Alive && v.State != VillagerState.Left && !dead0.Contains(v.Id)).ToList();
        _o.WriteLine($"ZZP {label} arm {Arm} {note} Y{w.Clock.Year} alive0 {alive0} alive {w.Population} "
            + $"starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} "
            + $"dead {died.Count} walking {(living == 0 ? 0 : walking * 1000 / living / 10.0):F1}% posed {posed} paved {w.Paths.PavedTiles} "
            + $"staked {w.Paths.StakedTiles} allLaidDay {allLaidDay} stone0 {stone0} stone {w.InStores(Goods.Stone)} stoneLow {(stoneLow == int.MaxValue ? -1 : stoneLow)}");
    }

    public static IEnumerable<object[]> Saves()
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return new[] { new object[] { "none", "none" } }; }
        var dirs = Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal).ToList();
        if (Environment.GetEnvironmentVariable("ZZ_SHARD") is string shard)
        {
            int k = int.Parse(shard.Split('/')[0]), n = int.Parse(shard.Split('/')[1]);
            dirs = dirs.Where((_, i) => i % n == k).ToList();
        }

        var rows = new List<object[]>();
        foreach (string d in dirs)
        {
            string? f = Directory.GetFiles(d, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (f is not null) { rows.Add(new object[] { Path.GetFileName(d), f }); }
        }

        return rows.Count == 0 ? new[] { new object[] { "none", "none" } } : rows;
    }
}

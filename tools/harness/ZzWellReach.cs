using System.Reflection;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1094's MEASUREMENT — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420). Joe's
// play note of 2026-12-06: the well's dry-year reach (`drought_well_reach_tiles`) 6 → 12. On the newest save of each folder under
// ZZ_SAVES (a COPY of his saves), lived-in only (Year 2+, 5 people+), read twice — once at each reach in ZZ_REACHES (6,12) — and
// never stepped: the field tiles a dry year would leave whole (`IsWatered`, the well or the river), and the buildings a fire
// would find water near (`WaterNear` over `WhatCouldBurn`, the fire's own two doors, by reflection). One ZZR line a save a reach.
//   cp tools/harness/ZzWellReach.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzWellReach --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzWellReach.cs
public sealed class ZzWellReach
{
    private readonly ITestOutputHelper _o;

    public ZzWellReach(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Read()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        int[] reaches = (Environment.GetEnvironmentVariable("ZZ_REACHES") ?? "6,12").Split(',').Select(int.Parse).ToArray();
        MethodInfo couldBurn = typeof(SimWorld).GetMethod("WhatCouldBurn", BindingFlags.NonPublic | BindingFlags.Instance)!;
        MethodInfo waterNear = typeof(SimWorld).GetMethod("WaterNear", BindingFlags.NonPublic | BindingFlags.Instance)!;
        foreach (string dir in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.Ordinal))
        {
            string[] saves = Directory.GetFiles(dir, "*.save");
            if (saves.Length == 0)
            {
                continue;
            }

            string newest = saves.OrderByDescending(File.GetLastWriteTimeUtc).First();
            foreach (int reach in reaches)
            {
                SaveOpened opened = SaveFile.Open(newest, ShippedConfig.Load() with { DroughtWellReachTiles = reach });
                if (opened.Loop is not SimLoop loop)
                {
                    _o.WriteLine($"ZZX {newest} refused {opened.Refusal}");
                    break;
                }

                SimWorld w = loop.World;
                int alive = w.Villagers.Count(v => v.Alive);
                if (w.Clock.Year < 2 || alive < 5)
                {
                    break;
                }

                var farms = w.Workplaces.Where(p => !p.IsSite && p.Kind == JobKind.Farmer).Select(p => p.Id).ToHashSet();
                int fieldTiles = 0, fieldWatered = 0;
                for (int y = w.Map.MinY; y < w.Map.MinY + w.Map.Height; y++)
                {
                    for (int x = w.Map.MinX; x < w.Map.MinX + w.Map.Width; x++)
                    {
                        var t = new GridPos(x, y);
                        if (farms.Contains(w.Zones.WorkGroundOwner(t)))
                        {
                            fieldTiles++;
                            fieldWatered += w.IsWatered(t) ? 1 : 0;
                        }
                    }
                }

                var burnables = (System.Collections.IList)couldBurn.Invoke(w, null)!;
                int near = 0;
                foreach (object b in burnables)
                {
                    object footprint = b.GetType().GetProperty("Footprint")!.GetValue(b)!;
                    near += (bool)waterNear.Invoke(w, new[] { footprint })! ? 1 : 0;
                }

                _o.WriteLine(
                    $"ZZR {Path.GetFileName(dir)} year {w.Clock.Year} alive {alive} reach {reach} wells {w.Wells.Count(x => !x.Closed)} "
                    + $"farms {farms.Count} field {fieldTiles} watered {fieldWatered} burnable {burnables.Count} waternear {near}");
            }
        }
    }
}

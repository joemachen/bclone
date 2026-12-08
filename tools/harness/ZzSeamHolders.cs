using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1094's READ OF JOE'S SAVE — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there (D420).
// Joe, 2026-12-06: "how does a rock seam belong to a forest hut??" — a quarry refused with "The rock there is forester's hut 1's".
// On every save under ZZ_SAVES (a COPY), every standing workplace that holds painted ground on a seam (stone or iron): its kind,
// its name, how many of its tiles lie on each seam, and whether it works that seam's face. Reads, never steps. One ZZH line each.
//   cp tools/harness/ZzSeamHolders.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzSeamHolders --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzSeamHolders.cs
public sealed class ZzSeamHolders
{
    private readonly ITestOutputHelper _o;

    public ZzSeamHolders(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Read()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        foreach (string save in Directory.GetFiles(folder, "*.save", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
        {
            SaveOpened opened = SaveFile.Open(save, ShippedConfig.Load());
            if (opened.Loop is not SimLoop loop)
            {
                continue;
            }

            SimWorld w = loop.World;
            var held = new Dictionary<int, int>();
            for (int y = w.Map.MinY; y < w.Map.MinY + w.Map.Height; y++)
            {
                for (int x = w.Map.MinX; x < w.Map.MinX + w.Map.Width; x++)
                {
                    var t = new GridPos(x, y);
                    int owner = w.Zones.WorkGroundOwner(t);
                    if (owner != 0 && TerrainRules.IsSeam(w.Map.TerrainAt(t)))
                    {
                        held[owner] = held.GetValueOrDefault(owner) + 1;
                    }
                }
            }

            foreach ((int id, int tiles) in held.OrderBy(p => p.Key))
            {
                if (w.FindWorkplace(id) is Workplace p && p.Kind is not (JobKind.Quarrier or JobKind.Miner))
                {
                    _o.WriteLine($"ZZH {Path.GetFileName(Path.GetDirectoryName(save))} {Path.GetFileName(save)} year {w.Clock.Year} {p.Kind} \"{p.Name}\" holds {tiles} seam tiles");
                }
            }
        }
    }
}

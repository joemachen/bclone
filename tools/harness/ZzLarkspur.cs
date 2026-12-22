using System.Reflection;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ The Larkspur play notes' read (2026-12-21) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED (D420).
// Opens ZZ_SAVE (a COPY of one of his saves) and reads, never steps:
//   ZZF — each barn: its fenced tiles against its painted pasture, and what else lies on its fenced tiles (home paint, plots, buildings).
//   ZZH — each household whose house or yard lies on another building's work ground or inside a fence.
//   ZZR — the residential paint lying on work ground, counted by the owner's kind.
//   ZZT — Tobin's road from each side's cheapest edge to where he would stand: tiles on water with no deck, and how far the view's
//         smoothed point strays from a bridge's line where his road crosses one.
//   cp tools/harness/ZzLarkspur.cs tests/Kith.Sim.Tests/
//   ZZ_SAVE=<save> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzLarkspur --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzLarkspur.cs
public sealed class ZzLarkspur
{
    private readonly ITestOutputHelper _o;

    public ZzLarkspur(ITestOutputHelper o) => _o = o;

    private static double D(Fixed f) => f.RawBits / (double)(1L << Fixed.FractionBits);

    [Fact]
    public void Read()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVE") is not string path)
        {
            return;
        }

        SaveOpened opened = SaveFile.Open(path, ShippedConfig.Load());
        Assert.True(opened.Loop is not null, opened.Refusal);
        SimWorld w = opened.Loop!.World;
        ZoneMap z = w.Zones;
        _o.WriteLine($"ZZ {Path.GetFileName(path)} {w.Clock.SeasonAndYear()} tick {w.Tick}");

        foreach (Workplace barn in w.Workplaces.Where(p => p.Kind == JobKind.Herdsman && !p.IsSite))
        {
            var fenced = barn.FencedTiles.Select(z.PositionOf).ToHashSet();
            var ground = z.WorkGroundOf(barn.Id).Select(z.PositionOf).ToHashSet();
            int resid = fenced.Count(t => z.IsResidential(t));
            int plots = fenced.Count(t => z.PlotOwner(t) != 0);
            int stands = fenced.Count(t => w.SomethingStandsAt(t));
            int forest = fenced.Count(t => w.Map.TerrainAt(t) == Terrain.Forest);
            _o.WriteLine($"ZZF barn {barn.Id} {barn.Name} {w.AnimalOf(barn)?.Name} head {barn.HerdHead} fenced {fenced.Count} stands {barn.FenceStands} "
                + $"ground {ground.Count} fenced-not-ground {fenced.Count(t => !ground.Contains(t))} ground-not-fenced {ground.Count(t => !fenced.Contains(t))} "
                + $"| on fenced: home paint {resid} plots {plots} built {stands} wood {forest}");
            foreach (int owner in fenced.Select(t => z.PlotOwner(t)).Where(o => o != 0).Distinct())
            {
                Household? h = w.FindHousehold(owner);
                _o.WriteLine($"ZZF   plot of {h?.Name} (home {h?.HomeTile}) has {fenced.Count(t => z.PlotOwner(t) == owner)} fenced tiles");
            }
        }

        foreach (Household h in w.Households)
        {
            if (h.HomeTile is not GridPos home)
            {
                continue;
            }

            var tiles = z.PlotOf(h.Id).Select(z.PositionOf).Append(home).Distinct().ToList();
            var owners = tiles.Select(t => z.WorkGroundOwner(t)).Where(o => o != 0).Distinct().ToList();
            var fences = tiles.Select(t => w.FencedPastureAt(t)).Where(b => b is not null).Select(b => b!.Id).Distinct().ToList();
            if (owners.Count > 0 || fences.Count > 0)
            {
                _o.WriteLine($"ZZH {h.Name} home {home}: on work ground of "
                    + string.Join(", ", owners.Select(o => $"{w.FindWorkplace(o)?.Name}({w.FindWorkplace(o)?.Kind}) x{tiles.Count(t => z.WorkGroundOwner(t) == o)}"))
                    + (fences.Count > 0 ? $"; inside fence of {string.Join(",", fences)}" : string.Empty));
            }
        }

        var byKind = new Dictionary<string, int>();
        for (int y = w.Map.MinY; y < w.Map.MinY + w.Map.Height; y++)
        {
            for (int x = w.Map.MinX; x < w.Map.MinX + w.Map.Width; x++)
            {
                var t = new GridPos(x, y);
                if (z.IsResidential(t) && z.WorkGroundOwner(t) is int o and not 0)
                {
                    string k = w.FindWorkplace(o)?.Kind.ToString() ?? "?";
                    byKind[k] = byKind.GetValueOrDefault(k) + 1;
                }
            }
        }

        _o.WriteLine($"ZZR home paint on work ground: {string.Join(", ", byKind.Select(kv => $"{kv.Key} {kv.Value}"))}");

        // Tobin's roads, as BeginTheVisit takes them.
        MethodInfo stand = typeof(SimWorld).GetMethod("CarterStand", BindingFlags.NonPublic | BindingFlags.Instance)!;
        MethodInfo edgeOn = typeof(SimWorld).GetMethod("CheapestEdgeOn", BindingFlags.NonPublic | BindingFlags.Instance)!;
        object?[] args = { null };
        var goal = (GridPos)stand.Invoke(w, args)!;
        _o.WriteLine($"ZZT stand {goal} ({args[0]}); bridges {w.Bridges.Count}");
        foreach (Bridge b in w.Bridges)
        {
            _o.WriteLine($"ZZT   bridge {b.Name} ({D(b.Near.X):F2},{D(b.Near.Y):F2})-({D(b.Far.X):F2},{D(b.Far.Y):F2}) closed {b.Closed} tiles {b.Tiles().Count}");
        }

        for (int side = 0; side < 4; side++)
        {
            if (edgeOn.Invoke(w, new object[] { side, goal }) is not GridPos edge)
            {
                _o.WriteLine($"ZZT side {side}: none");
                continue;
            }

            var route = new List<GridPos> { edge };
            route.AddRange(w.TravelCost.RouteFrom(edge, goal));
            int dry = 0, deck = 0, wet = 0;
            var notes = new List<string>();
            for (int i = 0; i < route.Count; i++)
            {
                GridPos t = route[i];
                bool water = w.Map.TerrainAt(t) == Terrain.Water;
                bool onDeck = w.DeckOn(t) != 0;
                if (!water)
                {
                    dry++;
                }
                else if (onDeck)
                {
                    deck++;
                }
                else
                {
                    wet++;
                    notes.Add($"WET {t}");
                }

                if (w.BridgeAt(t) is Bridge b)
                {
                    // The view's smoothed point (VillageMap.SmoothedPath), in its tile space (centre at x, y), against the bridge's line.
                    double px = t.X, py = t.Y;
                    if (i > 0 && i < route.Count - 1)
                    {
                        px = (route[i - 1].X + t.X + route[i + 1].X) / 3.0;
                        py = (route[i - 1].Y + t.Y + route[i + 1].Y) / 3.0;
                    }

                    double ax = D(b.Near.X) - 0.5, ay = D(b.Near.Y) - 0.5, bx = D(b.Far.X) - 0.5, by = D(b.Far.Y) - 0.5;
                    double dx = bx - ax, dy = by - ay, len = Math.Sqrt((dx * dx) + (dy * dy));
                    double off = len == 0 ? 0 : Math.Abs(((px - ax) * dy) - ((py - ay) * dx)) / len;
                    notes.Add($"{t}{(water ? "w" : "d")} off {off:F2}");
                }
            }

            _o.WriteLine($"ZZT side {side} from {edge}: {route.Count} tiles, dry {dry} deck {deck} wet {wet}");
            if (notes.Count > 0)
            {
                _o.WriteLine($"ZZT   {string.Join(" | ", notes)}");
            }
        }
    }
}

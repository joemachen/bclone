using System.Diagnostics; using System.Text.RegularExpressions; using Kith.Sim.Config; using Kith.Sim.Core; using Kith.Sim.Logging; using Kith.Sim.Persistence; using Kith.Sim.World; using Xunit;
namespace Kith.Sim.Tests;
public abstract class ZzYard
{
    internal static int Over(SimWorld w, Footprint f, int me) => f.ReachedTiles().Count(t => w.Zones.PlotOwner(t) is int o && o != 0 && o != me);
    protected static void Run(int part)
    {
        string dir = Environment.GetEnvironmentVariable("ZZ_IN")!; string mode = Environment.GetEnvironmentVariable("ZZ_MODE")!; var lines = new List<string>(); int k = 0;
        foreach (string f in Directory.GetFiles(dir, "*.save").OrderBy(x => x, StringComparer.Ordinal))
        {
            if (k++ % 4 != part) { continue; }
            string name = Path.GetFileNameWithoutExtension(f); SimConfig c = ShippedConfig.Load();
            /*CFG*/
            if (SaveFile.Open(f, c, new InMemoryLogSink()).Loop is not SimLoop loop) { continue; }
            SimWorld w = loop.World; int homes = w.Households.Count(h => h.HomePosition is not null);
            for (int i = 0; i < 8; i++)
            {
                var fam = new Household { Stockpile = w.NewStockpile(), Id = 9000 + (i * 7), Surname = "Zz" + i }; w.Households.Add(fam);
                long t = Stopwatch.GetTimestamp(); string row;
                try
                {
                    HomeSite s = Household.ChooseSite(w, w.Map.FoundingSite, fam.Id); double ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                    PlotShape p = w.PlotFor(s.Front, s.Facing, fam.Id); int yard = w.FencedTilesFor(p).Count - p.House.Count; int over = Over(w, w.HomeFootprintAt(s.Front, s.Facing), fam.Id);
                    Match m = Regex.Match(s.WhyHere, @"(\d+) tiles? to work, (\d+)"); row = $"{m.Groups[1].Value}|{m.Groups[2].Value}|{yard}|{over}|{ms:F0}|{s.Front}|{s.Facing.Raw}|{s.WhyHere}"; w.MarkHome(fam.Id, s);
                }
                catch (Household.NoRoomToBuildException e) { row = $"none||||{Stopwatch.GetElapsedTime(t).TotalMilliseconds:F0}|||{e.Message}"; lines.Add($"{name}|{homes}|{i}|{row}"); break; }
                lines.Add($"{name}|{homes}|{i}|{row}");
            }
        }
        File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("ZZ_OUT")!, $"yard-{mode}-{part}.txt"), lines);
    }
}
public sealed class ZzYard0 : ZzYard { [Fact] public void Go() => Run(0); }
public sealed class ZzYard1 : ZzYard { [Fact] public void Go() => Run(1); }
public sealed class ZzYard2 : ZzYard { [Fact] public void Go() => Run(2); }
public sealed class ZzYard3 : ZzYard { [Fact] public void Go() => Run(3); }

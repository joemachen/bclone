using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Kith.Sim.Core;
using Kith.Sim.Determinism;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1384's CHECK — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED after.
//
//   ZZ_SAVES=<folder of save folders, a COPY>  dotnet test ... -c Release --filter FullyQualifiedName~ZzChestGone
//     one ZZC line a save: village, file, year; the hut's tick in the file and as loaded; whether the cart stands, the chest's
//     remedies, the healer alive; the moments told by the load; the world's keys the load changed; the buildings gained and lost;
//     and, two years stepped on from the load and from a save of it, whether the two are the same village, with the autumns warned.
public sealed class ZzChestGone
{
    private readonly ITestOutputHelper _o;

    public ZzChestGone(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Read()
    {
        var lines = new ConcurrentBag<string>();
        string[] all = Directory.GetFiles(Environment.GetEnvironmentVariable("ZZ_SAVES")!, "*.save", SearchOption.AllDirectories);
        Parallel.ForEach(all, new ParallelOptions { MaxDegreeOfParallelism = 8 }, p =>
        {
            string at = $"{Path.GetFileName(Path.GetDirectoryName(p))} {Path.GetFileName(p).Replace(' ', '_')}";
            SaveOpened opened = SaveFile.Open(p, ShippedConfig.Load());
            if (opened.Loop is not SimLoop loop)
            {
                lines.Add($"ZZX {at} refused {opened.Refusal}");
                return;
            }

            SimWorld w = loop.World;
            ulong? learned = w.FirstIllnessTick;
            int told = w.Moments.Count(m => m.Title == "The founders' remedies" );
            BuildingKind[] kinds = Enum.GetValues<BuildingKind>().Where(k => w.BuildingsCatalog[k] is not null).ToArray();
            BuildingKind[] after = kinds.Where(w.IsUnlocked).ToArray();
            JsonObject saved = SaveGame.Capture(loop, "test", "now", "test");

            // As the file had it: learned by this load exactly when the hut's tick is the load's own and its moment waits.
            bool byTheLoad = learned == w.Tick && told > 0;
            if (byTheLoad) { w.FirstIllnessTick = null; }
            BuildingKind[] before = kinds.Where(w.IsUnlocked).ToArray();
            w.FirstIllnessTick = learned;

            SimLoop twin = SaveGame.Load(JsonNode.Parse(SaveFile.TextOf(saved))!.AsObject(), w.Config);
            int from = w.Moments.Count;
            for (int t = 0; t < w.Config.TicksPerYear * 2; t++) { loop.StepOnce(); twin.StepOnce(); }
            bool same = StateHash.Compute(w) == StateHash.Compute(twin.World);
            lines.Add($"ZZC {at} y{(ulong)(saved["world"]!["tick"]!.GetValue<string>() is string s ? Convert.ToUInt64(s, 16) : 0) / (ulong)w.Config.TicksPerYear + 1} healerId={w.FoundersHealerId} "
                + $"byLoad={byTheLoad} learned={learned?.ToString() ?? "-"} cart={(w.TheCart is null ? 0 : 1)} chest={w.FoundersRemedies} healer={(w.TheFoundersHealer is null ? 0 : 1)} fever={w.FirstFeverTick?.ToString() ?? "-"} "
                + $"gained=[{string.Join(",", after.Except(before))}] lost=[{string.Join(",", before.Except(after))}] twin={same} "
                + $"warned={w.Moments.Skip(from).Count(m => m.Title == "Fever comes with the winter")} toldAfter={w.Moments.Skip(from).Count(m => m.Title == "The founders' remedies")} "
                + (byTheLoad ? w.Moments.First(m => m.Title == "The founders' remedies").Body : string.Empty));
        });
        foreach (string l in lines.OrderBy(l => l, StringComparer.Ordinal)) { _o.WriteLine(l); }
    }
}

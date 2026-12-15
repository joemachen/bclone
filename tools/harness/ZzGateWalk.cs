using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE PHASE 6 GATE'S WALK CHECK (`specs/phase-6-exit-gate.md §8`) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/
// to run and DELETED from there before any commit (D420). Reads, never writes: every save named in ZZ_SAVES (a `;`-separated
// list of COPIES — never Joe's own folder) is opened on this build and stepped ZZ_YEARS (default 2) on, and what the player
// would see is printed in order: every moment raised (title and the start of its words, with the day), the day the first
// fever of each winter starts, the withered and blighted tiles at each autumn, every fire mark, and deaths by cause. It answers
// one question for gate item 6: on the save the QA checklist names, is each pressure's warning raised before it lands?
//
// ZZ_SAVES="<copy>/a.save;<copy>/b.save" ZZ_YEARS=2
//   dotnet test tests/Kith.Sim.Tests -c Release --filter ZzGateWalk --logger "console;verbosity=detailed"
public sealed class ZzGateWalk
{
    private readonly ITestOutputHelper _o;

    public ZzGateWalk(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Walk()
    {
        string? saves = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (saves is null) { return; }
        int years = int.TryParse(Environment.GetEnvironmentVariable("ZZ_YEARS"), out int y) ? y : 2;
        SimConfig config = ShippedConfig.Load();
        foreach (string path in saves.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            One(path.Trim(), config, years);
        }
    }

    private void One(string path, SimConfig config, int years)
    {
        SaveOpened opened = SaveFile.Open(path, config);
        if (opened.Loop is not SimLoop loop)
        {
            _o.WriteLine($"ZZG {Path.GetFileName(path)} REFUSED: {opened.Refusal} / {opened.Detail}");
            return;
        }

        SimWorld w = loop.World;
        string tag = Path.GetFileNameWithoutExtension(path);
        _o.WriteLine($"ZZG {tag} opened: {w.Name} {w.Clock}, {w.Population} alive; dry next {w.NextDryYear} (told for {w.DryYearToldFor}), "
            + $"blight next {w.NextBlightYear} (told for {w.BlightToldFor}), fire {(w.FireOn ? "on" : "off")}");
        int moments = w.Moments.Count;
        var deadBefore = w.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();
        int feverYear = -1, withered = 0, blighted = 0, fires = 0;
        int days = years * 4 * config.DaysPerSeason;
        for (int d = 0; d < days; d++)
        {
            loop.Step(config.TicksPerDay);
            for (; moments < w.Moments.Count; moments++)
            {
                Moment m = w.Moments[moments];
                string body = m.LogLine.Length > 260 ? m.LogLine[..260] + "…" : m.LogLine;
                _o.WriteLine($"ZZG {tag} {w.Clock} MOMENT [{string.Join(",", m.Marks)}] {m.Title}: {body}");
            }

            if (feverYear != w.Clock.Year && w.Villagers.Any(v => v.Alive && v.FeverDay > 0))
            {
                feverYear = w.Clock.Year;
                _o.WriteLine($"ZZG {tag} {w.Clock} FEVER first case this winter: {w.Villagers.Count(v => v.Alive && v.FeverDay > 0)} fevered");
            }

            if (w.WitheredTiles.Count != withered)
            {
                withered = w.WitheredTiles.Count;
                if (withered > 0) { _o.WriteLine($"ZZG {tag} {w.Clock} WITHERED {withered} tiles"); }
            }

            if (w.BlightedTiles.Count != blighted)
            {
                blighted = w.BlightedTiles.Count;
                if (blighted > 0) { _o.WriteLine($"ZZG {tag} {w.Clock} BLIGHTED {blighted} tiles"); }
            }

            if (w.FireMarks.Count > fires)
            {
                foreach (FireMark f in w.FireMarks.Skip(fires))
                {
                    _o.WriteLine($"ZZG {tag} {w.Clock} FIRE at {f.Site} {(f.Scorched ? "scorched (a well near)" : "burnt")}");
                }
            }

            fires = w.FireMarks.Count;
        }

        var died = w.Villagers.Where(v => !v.Alive && !deadBefore.Contains(v.Id) && v.DiedAtTick is not null)
            .GroupBy(v => v.CauseOfDeath).Select(g => $"{g.Key} {g.Count()}");
        _o.WriteLine($"ZZG {tag} end {w.Clock}: {w.Population} alive; died since the load: {string.Join(", ", died)}");
    }
}

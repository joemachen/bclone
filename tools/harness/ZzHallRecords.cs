using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ W13's MEASUREMENT (`specs/town-hall.md §12`) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and
// DELETED from there (D420). One reading over ZZ_SAVES (a COPY of Joe's saves), every save, never stepped:
//  ZZH  — every save: the year, the living, the hall (raised year or 0), people ever, dead, gone.
//  ZZHF — a save with a hall: each founder, how they died and how old.
//  ZZHK — a save with a hall: techniques known / established / lost (unknown with a last knower), records on shelves,
//         living masters, masters ever (dead included), trades with a master ever, distinct building kinds standing,
//         food ever produced / eaten, the most ever alive.
//   cp tools/harness/ZzHallRecords.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<copy> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzHallRecords --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzHallRecords.cs
public sealed class ZzHallRecords
{
    private readonly ITestOutputHelper _o;

    public ZzHallRecords(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Read()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        foreach (string dir in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.Ordinal))
        {
            string name = Path.GetFileName(dir);
            foreach (string save in Directory.GetFiles(dir, "*.save").OrderBy(File.GetLastWriteTimeUtc))
            {
                SimWorld? w = Open(save, name);
                if (w is null)
                {
                    continue;
                }

                string at = $"{name} {Path.GetFileNameWithoutExtension(save)}";
                int tpy = w.Config.TicksPerYear;
                int dead = w.Villagers.Count(v => v.DiedAtTick is not null);
                int left = w.Villagers.Count(v => v.DiedAtTick is null && v.LeftAtTick is not null);
                int hallYear = w.TownHall is TownHall h ? (int)(h.RaisedAtTick / (ulong)tpy) : 0;
                _o.WriteLine($"ZZH {at} y{w.Clock.Year} alive {w.Population} ever {w.Villagers.Count} dead {dead} left {left} "
                    + $"hall {(w.TownHall is null ? "-" : "y" + hallYear)} owed {(w.ATownHallIsOwed ? 1 : 0)} gone {(w.SaidTheFoundersAreGone ? 1 : 0)}");
                if (!w.SaidTheFoundersAreGone)
                {
                    continue;
                }

                foreach (Villager f in w.Villagers.Where(v => v.Founder))
                {
                    _o.WriteLine($"ZZHF {at} {f.FullName} age {f.AgeYears} cause {f.CauseOfDeath} died y{(f.DiedAtTick is ulong d ? (int)(d / (ulong)tpy) : -1)} "
                        + $"winters {f.WintersSurvived}");
                }

                int known = 0, established = 0, lost = 0;
                for (int t = 0; t < w.KnowledgeStates.Length; t++)
                {
                    switch (w.KnowledgeStates[t])
                    {
                        case KnowledgeState.Known: known++; break;
                        case KnowledgeState.Established: established++; break;
                        default: if (w.LastKnowerIds[t] != 0) { lost++; } break;
                    }
                }

                int shelved = w.Libraries.Sum(l => l.Records.Count);
                int mastersAlive = w.Villagers.Count(v => v.Alive && v.Skills.Any(s => s.Mastered));
                int mastersEver = w.Villagers.Count(v => v.Skills.Any(s => s.Mastered));
                int skillsMastered = w.Villagers.SelectMany(v => v.Skills).Where(s => s.Mastered).Select(s => s.SkillId).Distinct().Count();
                var kinds = new HashSet<BuildingKind>();
                foreach (Workplace p in w.Workplaces)
                {
                    if (!p.IsSite && w.BuildingKindOf(p) is BuildingKind k)
                    {
                        kinds.Add(k);
                    }
                }

                foreach (Household hh in w.Households)
                {
                    if (hh.HomeTile is not null)
                    {
                        kinds.Add(hh.HomeKind);
                    }
                }

                _o.WriteLine($"ZZHK {at} y{w.Clock.Year} techniques {w.KnowledgeStates.Length} known {known} established {established} lost {lost} "
                    + $"shelved {shelved} libraries {w.Libraries.Count} masters-alive {mastersAlive} masters-ever {mastersEver} "
                    + $"skills-mastered {skillsMastered}/{w.Config.Skills.Count} kinds {kinds.Count}+stores {w.StoreBuildings.Count} wells {w.Wells.Count} "
                    + $"food-made {w.FoodEverProduced} eaten {w.FoodEverEaten} most-alive {w.MostEverAlive}");
            }
        }
    }

    private SimWorld? Open(string save, string name)
    {
        try
        {
            SaveOpened opened = SaveFile.Open(save, ShippedConfig.Load());
            if (opened.Loop is SimLoop loop)
            {
                return loop.World;
            }

            _o.WriteLine($"ZZX {name} {Path.GetFileName(save)} refused");
        }
        catch (Exception e)
        {
            _o.WriteLine($"ZZX {name} {Path.GetFileName(save)} threw {e.GetType().Name}");
        }

        return null;
    }
}

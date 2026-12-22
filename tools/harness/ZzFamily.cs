using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ THE FAMILY PROPOSAL'S MEASUREMENT (`specs/family.md §2`, D1370) — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/
// to run and DELETED from there (D420). Reads each village's newest save as it stands — its whole history, nothing stepped —
// for what Joe's three family ideas would change: widows (a partner dead while they lived on), orphans (both recorded parents
// gone before the child was grown), and houses where only children live.
//  ZZF  — one village: year, alive, people ever; widowed ever, of them widowed under fertility_max_age, their years alone
//         (median), widowed alive now; children with both parents recorded, orphaned of those, their fates; child-only
//         houses now; whether a market stall stands.
//  ZZFO — each orphan: age orphaned, how the parents went, the child's fate.
//   cp tools/harness/ZzFamily.cs tests/Kith.Sim.Tests/
//   ZZ_SAVES=<a COPY of saves> dotnet test tests/Kith.Sim.Tests -c Release --filter ZzFamily --logger "console;verbosity=detailed"
//   rm tests/Kith.Sim.Tests/ZzFamily.cs
public sealed class ZzFamily
{
    private readonly ITestOutputHelper _o;

    public ZzFamily(ITestOutputHelper o) => _o = o;

    [Fact]
    public void Saves()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is not string folder)
        {
            return;
        }

        foreach (string village in Directory.GetDirectories(folder).OrderBy(s => s, StringComparer.Ordinal))
        {
            string? newest = Directory.GetFiles(village, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (newest is null)
            {
                continue;
            }

            SaveOpened opened = SaveFile.Open(newest, ShippedConfig.Load());
            if (opened.Loop is not SimLoop loop)
            {
                _o.WriteLine($"ZZX {Path.GetFileName(village)} refused");
                continue;
            }

            Read(Path.GetFileName(village), loop.World);
        }
    }

    private void Read(string name, SimWorld w)
    {
        ulong year = (ulong)w.Config.TicksPerYear;
        ulong now = w.Tick;
        int alive = w.Villagers.Count(v => v.Alive);

        // Widows: a partner gone by death while they were still here.
        var alone = new List<double>();
        int widowed = 0, young = 0, widowedNow = 0;
        foreach (Villager v in w.Villagers)
        {
            if (v.PartnerId == 0 || w.FindVillager(v.PartnerId) is not Villager p || p.DiedAtTick is not ulong pd)
            {
                continue;
            }

            ulong mine = v.GoneAtTick ?? now;
            if (mine <= pd)
            {
                continue;
            }

            widowed++;
            double ageThen = ((long)pd - v.BirthTick) / (double)year;
            if (ageThen <= w.Config.FertilityMaxAge)
            {
                young++;
            }

            alone.Add((mine - pd) / (double)year);
            _o.WriteLine($"ZZFW {name} widowed at {ageThen:F0}, alone {(mine - pd) / (double)year:F1} years, {(v.Alive ? "alive" : v.CauseOfDeath.ToString())}");
            if (v.Alive)
            {
                widowedNow++;
            }
        }

        // Orphans: both recorded parents gone (died or left) before the child was grown.
        int known = 0, orphans = 0, grew = 0, diedYoung = 0, stillChildren = 0;
        foreach (Villager c in w.Villagers)
        {
            if (c.ParentIds.First == 0 || w.FindVillager(c.ParentIds.First) is not Villager a || w.FindVillager(c.ParentIds.Second) is not Villager b)
            {
                continue;
            }

            known++;
            ulong grown = (ulong)(c.BirthTick + ((long)w.Config.AdultAge * (long)year));
            ulong? lastGone = a.GoneAtTick is ulong ag && b.GoneAtTick is ulong bg ? Math.Max(ag, bg) : null;
            if (lastGone is not ulong lg || lg >= grown || (c.GoneAtTick is ulong cg && cg <= lg))
            {
                continue;
            }

            orphans++;
            string fate = c.DiedAtTick is ulong cd && cd < grown ? $"died a child ({c.CauseOfDeath})"
                : c.LeftAtTick is ulong cl && cl < grown ? "left a child"
                : now < grown ? "a child still" : "grew up";
            diedYoung += fate.StartsWith("died", StringComparison.Ordinal) ? 1 : 0;
            grew += fate == "grew up" ? 1 : 0;
            stillChildren += fate == "a child still" ? 1 : 0;
            string how = $"{(a.DiedAtTick is null ? "left" : a.CauseOfDeath.ToString())}+{(b.DiedAtTick is null ? "left" : b.CauseOfDeath.ToString())}";
            _o.WriteLine($"ZZFO {name} age {((long)lg - c.BirthTick) / (double)year:F1} parents {how} -> {fate}; house members alive now "
                + $"{w.Villagers.Count(x => x.Alive && x.HouseholdId == c.HouseholdId)}");
        }

        int childHouses = 0;
        foreach (Household h in w.Households)
        {
            var living = w.Villagers.Where(v => v.Alive && v.HouseholdId == h.Id).ToList();
            if (living.Count > 0 && living.All(v => !v.CanWork))
            {
                childHouses++;
            }
        }

        bool market = w.Workplaces.Any(x => x.Kind == JobKind.Marketer && !x.IsSite);
        var kids = w.Villagers.Where(v => v.Alive && !v.CanWork).ToList();
        int pupils = kids.Count(v => v.IsPupil);
        int small = kids.Count(v => v.AgeYears < w.Config.SchoolStartingAge);
        _o.WriteLine($"ZZFC {name} children {kids.Count} pupils {pupils} under-school-age {small} school {w.Workplaces.Any(x => x.Kind == JobKind.Teacher && !x.IsSite)}");
        alone.Sort();
        string med = alone.Count == 0 ? "-" : alone[alone.Count / 2].ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
        _o.WriteLine($"ZZF {name} year {now / year} alive {alive} ever {w.Villagers.Count} widowed {widowed} young {young} alone-median {med} "
            + $"widowed-now {widowedNow} parents-known {known} orphans {orphans} grew {grew} died-young {diedYoung} still {stillChildren} "
            + $"child-houses {childHouses} market {market}");
    }
}

using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1037's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). `specs/warm-clothing.md` (W10): what a wool coat would do to Joe's lived-in villages, measured before a line
// of it exists.
//
// ZZ_STATIC=1 — no stepping. One ZZS line a save: year, people, ages (under the coat age, coat age to adult, adults), the coated,
//   clothing held, households with a child under the coat age / under adult age / none, the town hall, trading post, barns, pasture
//   tiles, head, herdsmen, boats that came, the tailor, leather ever held, the post's order for animals, the neighbours' head, fences.
// ZZ_ARM — stepped ZZ_YEARS (5) from the load, one ZZW line a save:
//   base   — as built;
//   leather — POSED: every villager from the coat age always wears a leather coat (supply never short) — what today's coat gives;
//   wool    — POSED: every villager from the coat age is never chilled outdoors or under a fireless roof (D723's coat, worn by all);
//   wooladult — the same for adults only (from adult_age); children from the coat age wear today's leather coat, posed;
//   Measured: alive, dead by cause, cold deaths, get-warm crossings (a villager's cold rising through the break-off line, the
//   moment `ChillTheUnsheltered` says *"… is going in to get warm"*), villager-ticks seeking shelter, cold days (contentment's
//   count), cold winters (six or more cold days, morale's), the households whose hearth went out with somebody at home chilled.
//
//   OnSaves — ZZ_SAVES (COPIES of Joe's saves, `cp -rp`); the newest of each folder; lived-in only (Year 2+, 5 people+). ZZ_SHARD=k/n.
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzWool --logger "console;verbosity=detailed"`; delete.
public sealed class ZzWool
{
    private readonly ITestOutputHelper _o;

    public ZzWool(ITestOutputHelper o) => _o = o;

    private static string Arm => Environment.GetEnvironmentVariable("ZZ_ARM") ?? "base";
    private static int Env(string name, int fallback) => int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : fallback;

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder, string file)
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is null || file == "none") { return; }
        SaveOpened opened;
        try { opened = SaveFile.Open(file, ShippedConfig.Load()); }
        catch (Exception e) { _o.WriteLine($"ZZX {folder} {e.GetType().Name}"); return; }
        if (opened.Loop is null) { _o.WriteLine($"ZZX {folder} refused"); return; }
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

    private void Static(string label, SimWorld w)
    {
        int coatAge = w.Config.CoatAge, adult = w.Config.AdultAge;
        var alive = w.Villagers.Where(v => v.Alive && v.State != VillagerState.Left).ToList();
        int small = alive.Count(v => v.AgeYears < coatAge);
        int school = alive.Count(v => v.AgeYears >= coatAge && v.AgeYears < adult);
        int adults = alive.Count(v => v.AgeYears >= adult);
        int coated = alive.Count(v => v.AgeYears >= coatAge && v.CoatDays > 0);
        int coatedAdults = alive.Count(v => v.AgeYears >= adult && v.CoatDays > 0);
        var homes = alive.GroupBy(v => v.HouseholdId).ToList();
        int hhSmall = homes.Count(g => g.Any(v => v.AgeYears < coatAge));
        int hhChild = homes.Count(g => g.Any(v => v.AgeYears < adult));
        var barns = w.Workplaces.Where(x => x.Kind == JobKind.Herdsman && !x.IsSite).ToList();
        int pasture = barns.Sum(b => w.Zones.WorkGroundTiles(b.Id));
        int head = barns.Sum(b => b.HerdHead);
        int herdsmen = barns.Sum(b => b.WorkerIds.Count);
        bool post = w.Workplaces.Any(x => x.Kind == JobKind.Merchant && !x.IsSite);
        bool tailor = w.Workplaces.Any(x => x.Kind == JobKind.Tailor && !x.IsSite);
        _o.WriteLine($"ZZS {label} Y{w.Clock.Year} pop {alive.Count} small {small} school {school} adults {adults} coated {coated} coatedAdults {coatedAdults} "
            + $"clothing {w.InStores(Goods.Clothing)} leather {w.InStores(Goods.Leather)} hh {homes.Count} hhSmall {hhSmall} hhChild {hhChild} "
            + $"hall {(w.TownHall is null ? 0 : 1)} post {(post ? 1 : 0)} barnKnown {(w.IsUnlocked(BuildingKind.Barn) ? 1 : 0)} barns {barns.Count} pasture {pasture} "
            + $"head {head} herdsmen {herdsmen} boats {w.BoatsEverCame} tailor {(tailor ? 1 : 0)} tailorKnown {(w.IsUnlocked(BuildingKind.TailorShop) ? 1 : 0)} "
            + $"leatherEver {w.LeatherEverHeld} firewood {w.InStores(Goods.Firewood)} hay {w.InStores(Goods.Hay)} buyHead {(w.TradeBuyHead is int bh ? bh : -1)} "
            + $"nAnimals {string.Join(",", w.NeighbourStocks.Select(n => n.Animals))} fenced {barns.Count(b => b.FenceStands)}");
    }

    private void Step(string label, SimLoop loop)
    {
        SimWorld w = loop.World;
        int years = Env("ZZ_YEARS", 5);
        int coatAge = w.Config.CoatAge, adult = w.Config.AdultAge;
        int warnAt = w.Config.ExposureThreshold * w.Config.SeekShelterPercent / 100;
        int alive0 = w.Population;
        var dead0 = w.Villagers.Where(v => !v.Alive || v.State == VillagerState.Left).Select(v => v.Id).ToHashSet();
        long crossings = 0, crossingsCoatAge = 0, crossingsAdults = 0, seeking = 0, coldDays = 0, coldWinters = 0, hearthOutChill = 0;
        var cold = new Dictionary<int, int>();

        bool Posed(Villager v) => Arm switch
        {
            "wool" => v.AgeYears >= coatAge,
            "wooladult" => v.AgeYears >= adult,
            _ => false,
        };

        bool Leathered(Villager v) => Arm switch
        {
            "leather" => v.AgeYears >= coatAge,
            "wooladult" => v.AgeYears >= coatAge && v.AgeYears < adult,
            _ => false,
        };

        for (int t = 0; t < w.Config.TicksPerYear * years; t++)
        {
            cold.Clear();
            foreach (Villager v in w.Villagers)
            {
                if (!v.Alive) { continue; }
                cold[v.Id] = v.Cold;
                if (Leathered(v) && v.CoatDays < 10) { v.CoatDays = 100; }
            }

            loop.StepOnce();
            foreach (Villager v in w.Villagers)
            {
                if (!v.Alive || !cold.TryGetValue(v.Id, out int before)) { continue; }
                if (Posed(v) && v.Cold > before)
                {
                    // ⭐ The posed wool coat: no chill outdoors and none under a fireless roof — whatever the tick added is taken back.
                    v.Cold = before;
                }

                if (before < warnAt && v.Cold >= warnAt)
                {
                    crossings++;
                    crossingsCoatAge += v.AgeYears >= coatAge && v.AgeYears < adult ? 1 : 0;
                    crossingsAdults += v.AgeYears >= adult ? 1 : 0;
                }

                seeking += v.State == VillagerState.SeekingShelter ? 1 : 0;
                if (v.Cold > 0 && w.HouseholdAt(v.Tile) is Household h && h.Stockpile.Firewood == 0 && w.ShelterAt(v.Tile) == Shelter.Roof)
                {
                    hearthOutChill++;
                }
            }

            if (w.Clock.IsWinter && w.Clock.DayOfSeason == w.Config.DaysPerSeason && t % w.Config.TicksPerDay == w.Config.TicksPerDay - 1)
            {
                foreach (Villager v in w.Villagers)
                {
                    if (!v.Alive) { continue; }
                    coldDays += v.ColdDaysThisWinter;
                    coldWinters += v.ColdDaysThisWinter >= 6 ? 1 : 0;
                }
            }
        }

        var died = w.Villagers.Where(v => !v.Alive && v.State != VillagerState.Left && !dead0.Contains(v.Id)).ToList();
        int left = w.Villagers.Count(v => v.State == VillagerState.Left && !dead0.Contains(v.Id));
        _o.WriteLine($"ZZW {label} arm {Arm} Y{w.Clock.Year} alive0 {alive0} alive {w.Population} dead {died.Count} "
            + $"cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} "
            + $"left {left} warm {crossings} warmSchool {crossingsCoatAge} warmAdult {crossingsAdults} seeking {seeking} coldDays {coldDays} "
            + $"coldWinters {coldWinters} hearthOutChill {hearthOutChill} coats {w.Villagers.Count(v => v.Alive && v.CoatDays > 0)} "
            + $"clothing {w.InStores(Goods.Clothing)}");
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

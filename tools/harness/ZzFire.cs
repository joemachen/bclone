using System.Reflection;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1015's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). `specs/fire-and-blight.md` (W8 piece 2): what a fire and a blight would do to Joe's lived-in villages as the
// game is built today, before a number is typed. Nothing here is the game's way — every fire and blight is posed from the test side.
//
// ZZ_STATIC=1 — no stepping. One ZZT line a save: people, homes, buildings that would burn, the "blocks" they stand in (buildings
//   within ZZ_GAP-style gaps of each other: 0 = touching, edge or corner; 1 = one free tile between; 2 = two), wells in reach, what a
//   home and a store hold, builders, libraries and their records, farms and crops. One ZZK line per gap: what a fire started at each
//   hearth (a home, the smithy, the bakery, the brewery, the tavern, the school) would take if it spread through its block, with and
//   without "a building with a well within ZZ_WELL (6) tiles of it does not catch".
// ZZ_ARM — stepped ZZ_YEARS (3) from the load against `base`:
//   base     — as built;
//   fire     — at the first day of ZZ_WHEN (summer|winter), a hashed hearth building catches; the fire spreads through its block at
//              gap ZZ_GAP (1), sparing a building with a well within ZZ_WELL tiles (-1 = no well spares); each burnt building is
//              closed at once with a repair raised (the ruin's machinery — the repair recipe, cheaper than a rebuild), and what it
//              held is gone (ZZ_KEEP=1 keeps the contents);
//   granary  — at the first day of ZZ_WHEN, the store holding the most food burns alone, its contents gone;
//   library  — at once, the library holding the most records burns; one day stepped; the techniques that fall to Unknown;
//   blight   — at the first ripening, ZZ_PCT (100) % of the ripe tiles of the crop with the most ripe tiles wither (bare Field, the
//              crop kept — drought's way); ZZ_DRY=1 also withers half of the other crop's tiles out of a well's 6 / the river's 2;
//              ZZ_RUN (1) ripenings running.
//   real     — ⭐ D1017, build A built: THE GAME'S OWN BLIGHT, told at the load as the real code tells it (the crop most farms are
//              set to grow, `TheCropMostFarmsGrow`; this year's if the sowing is still to ripen, else next year's), and left to the
//              sim — the ripening blackens it, rotation holds its half, the farms' lesson skipped, the frost clears it. The farms
//              are left on their crops: the warning unheeded, the worst case. Pair it with `base` and ZZ_NOBLIGHT=1 (blight off
//              in the config, so neither arm meets a blight of its own). One ZZB line a save beside the ZZF line.
//   realfire — ⭐ D1021, build B built: THE GAME'S OWN FIRE. A dry year is posed told for the coming summer (this year's if its
//              fire day is still to come, else next year's) and the sim is left to it — the hashed day, the hashed hearth, the
//              well, the one-step leap, the rebuild first, the family taken in. Pair it with ZZ_NOFIRE=1 (fire off in the config,
//              the same dry year posed) for the village without it. One ZZX line a save.
//
//   OnSaves — ZZ_SAVES (COPIES of Joe's saves); the newest of each folder; lived-in only (Year 2+, 5 people+). ZZ_SHARD=k/n.
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzFire --logger "console;verbosity=detailed"`; delete.
public sealed class ZzFire
{
    private readonly ITestOutputHelper _o;

    public ZzFire(ITestOutputHelper o) => _o = o;

    private static string Arm => Environment.GetEnvironmentVariable("ZZ_ARM") ?? "base";
    private static int Env(string name, int fallback) => int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : fallback;

    private static readonly MethodInfo Release =
        typeof(SimWorld).GetMethod("ReleaseWorkers", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("SimWorld.ReleaseWorkers not found");

    private static readonly BuildingKind[] HearthKinds =
        { BuildingKind.Smithy, BuildingKind.Bakery, BuildingKind.Brewery, BuildingKind.Tavern, BuildingKind.School };

    private static readonly BuildingKind[] NeverBurn =
    {
        BuildingKind.Well, BuildingKind.Bridge, BuildingKind.StoneBridge, BuildingKind.Quarry, BuildingKind.Mine,
        BuildingKind.PastureFence, BuildingKind.CemeterySmall, BuildingKind.CemeteryMedium, BuildingKind.CemeteryLarge,
    };

    private sealed record B(int Index, string What, BuildingKind Kind, GridPos[] Tiles, double Cx, double Cy, bool Burns, bool Hearth, bool Home, object Ref);

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder, string file)
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null || file == "none") { return; }
        SaveOpened opened;
        SimConfig config = Environment.GetEnvironmentVariable("ZZ_NOBLIGHT") == "1" ? ShippedConfig.Load() with { BlightAfterHarvests = 0 } : ShippedConfig.Load();
        if (Environment.GetEnvironmentVariable("ZZ_NOFIRE") == "1")
        {
            config = config with { FireInDrySummers = false };
        }
        try { opened = SaveFile.Open(file, config); }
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

        if (Arm == "library")
        {
            Library(label, opened.Loop);
            return;
        }

        Step(label, opened.Loop);
    }

    // ---------------------------------------------------------------
    //  What stands, and what touches what
    // ---------------------------------------------------------------

    private static List<B> Buildings(SimWorld w)
    {
        var list = new List<B>();
        var seen = new HashSet<string>();

        void Add(string what, BuildingKind kind, Footprint shape, bool home, object r)
        {
            GridPos[] tiles = shape.CoveredTiles().ToArray();
            if (tiles.Length == 0) { return; }
            string key = string.Join(";", tiles.OrderBy(t => t.X).ThenBy(t => t.Y).Select(t => $"{t.X},{t.Y}"));
            if (!seen.Add(key)) { return; }
            bool burns = !NeverBurn.Contains(kind)
                && !(Environment.GetEnvironmentVariable("ZZ_STONE") == "1" && kind is BuildingKind.Cottage or BuildingKind.Manor);
            bool hearth = home || HearthKinds.Contains(kind);
            list.Add(new B(list.Count, what, kind, tiles, tiles.Average(t => t.X), tiles.Average(t => t.Y), burns, hearth, home, r));
        }

        foreach (Household h in w.Households)
        {
            if (h.HasHome && w.HomeFootprintOf(h) is Footprint f && w.LivingMembersOf(h) > 0) { Add("home", h.HomeKind, f, true, h); }
        }

        foreach (StoreBuilding s in w.StoreBuildings)
        {
            if (w.BuildingKindOf(s) is BuildingKind k) { Add("store", k, s.Footprint, false, s); }
        }

        foreach (Workplace x in w.Workplaces)
        {
            if (x.IsSite || SimWorld.IsABridgeSite(x) || SimWorld.StandsOnABuilding(x)) { continue; }
            if (w.BuildingKindOf(x) is BuildingKind k) { Add("work", k, x.Footprint, false, x); }
        }

        foreach (Library l in w.Libraries) { Add("library", l.Kind, l.Footprint, false, l); }
        if (w.TownHall is TownHall hall) { Add("hall", BuildingKind.TownHall, hall.Footprint, false, hall); }
        foreach (Well x in w.Wells) { Add("well", BuildingKind.Well, x.Footprint, false, x); }
        return list;
    }

    /// <summary>For each burnable building, the burnable buildings within gap g of it (Chebyshev between tiles ≤ g + 1).</summary>
    private static List<int>[] Neighbours(List<B> bs, int gap)
    {
        var owner = new Dictionary<(int, int), int>();
        foreach (B b in bs.Where(b => b.Burns))
        {
            foreach (GridPos t in b.Tiles) { owner[(t.X, t.Y)] = b.Index; }
        }

        var next = new List<int>[bs.Count];
        for (int i = 0; i < bs.Count; i++) { next[i] = new List<int>(); }
        int r = gap + 1;
        foreach (B b in bs.Where(b => b.Burns))
        {
            var found = new HashSet<int>();
            foreach (GridPos t in b.Tiles)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (owner.TryGetValue((t.X + dx, t.Y + dy), out int o) && o != b.Index) { found.Add(o); }
                    }
                }
            }

            next[b.Index].AddRange(found.OrderBy(x => x));
        }

        return next;
    }

    private static double WellDistance(SimWorld w, B b)
    {
        double best = double.MaxValue;
        foreach (Well x in w.Wells)
        {
            if (x.Closed) { continue; }
            GridPos p = x.Tile;
            foreach (GridPos t in b.Tiles)
            {
                double d = Math.Sqrt(((p.X - t.X) * (p.X - t.X)) + ((p.Y - t.Y) * (p.Y - t.Y)));
                best = Math.Min(best, d);
            }
        }

        return best;
    }

    /// <summary>What a fire started at <paramref name="start"/> burns: its block, a building with a well within reach not catching.</summary>
    private static List<int> Spread(int start, List<int>[] next, double[] wellAt, int wellReach)
    {
        var burnt = new List<int> { start };
        var seen = new HashSet<int> { start };
        var queue = new Queue<int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            int at = queue.Dequeue();
            foreach (int n in next[at])
            {
                if (!seen.Add(n)) { continue; }
                if (wellReach >= 0 && wellAt[n] <= wellReach) { continue; }
                burnt.Add(n);
                queue.Enqueue(n);
            }
        }

        return burnt;
    }

    private static int Food(SimWorld w, Stockpile s) => w.GoodsCatalog.EdibleGoods.Sum(g => s[g]);

    private static int FoodOf(SimWorld w, B b) => b.Ref switch
    {
        Household h => Food(w, h.Stockpile),
        StoreBuilding s => Food(w, s.Store),
        Workplace x => Food(w, x.Store),
        _ => 0,
    };

    private static int GoodOf(B b, Goods g) => b.Ref switch
    {
        Household h => h.Stockpile[g],
        StoreBuilding s => s.Store[g],
        Workplace x => x.Store[g],
        _ => 0,
    };

    private static int PeopleIn(SimWorld w, B b) => b.Ref is Household h ? w.LivingMembersOf(h) : 0;

    private void Static(string label, SimWorld w)
    {
        List<B> bs = Buildings(w);
        var burnable = bs.Where(b => b.Burns).ToList();
        var homes = bs.Where(b => b.Home).ToList();
        double[] wellAt = bs.Select(b => WellDistance(w, b)).ToArray();
        int foodAll = w.FoodHeldAnywhere();
        int foodHomes = homes.Sum(b => FoodOf(w, b));
        int foodStores = bs.Where(b => b.What == "store").Sum(b => FoodOf(w, b));
        B? bigStore = bs.Where(b => b.What == "store").OrderByDescending(b => FoodOf(w, b)).FirstOrDefault();
        int bigStoreFood = bigStore is null ? 0 : FoodOf(w, bigStore);
        int stores = bs.Count(b => b.What == "store");
        int builders = w.Workplaces.Where(x => x.Kind == JobKind.Builder && !x.IsSite).Sum(x => x.WorkerIds.Count);
        int builderHuts = w.Workplaces.Count(x => x.Kind == JobKind.Builder && !x.IsSite);
        int records = w.Libraries.Sum(l => l.Records.Count);
        int established = w.KnowledgeStates.Count(s => s == KnowledgeState.Established);
        var farms = w.Workplaces.Where(x => x.Kind == JobKind.Farmer && !x.IsSite).ToList();
        int stoneHomes = homes.Count(b => b.Kind is BuildingKind.Cottage or BuildingKind.Manor);
        int Within(double r) => burnable.Count(b => wellAt[b.Index] <= r);
        int HomesWithin(double r) => homes.Count(b => wellAt[b.Index] <= r);

        List<int>[] g0 = Neighbours(bs, 0);
        _o.WriteLine($"ZZT {label} Y{w.Clock.Year} {w.Clock.Season} pop {w.Population} homes {homes.Count} stoneHomes {stoneHomes} burnable {burnable.Count} "
            + $"hearths {bs.Count(b => b.Hearth)} wells {w.Wells.Count(x => !x.Closed)} burnW4 {Within(4)} burnW6 {Within(6)} burnW8 {Within(8)} "
            + $"homesW4 {HomesWithin(4)} homesW6 {HomesWithin(6)} homesW8 {HomesWithin(8)} touching0 {homes.Count(b => g0[b.Index].Count > 0)} "
            + $"foodAll {foodAll} foodHomes {foodHomes} foodStores {foodStores} stores {stores} bigStoreFood {bigStoreFood} "
            + $"eatLast {w.FoodEatenLastYear} logsStores {bs.Where(b => b.What == "store").Sum(b => GoodOf(b, Goods.Logs))} "
            + $"wood {homes.Sum(b => GoodOf(b, Goods.Firewood))} builders {builders} builderHuts {builderHuts} libs {w.Libraries.Count} records {records} "
            + $"established {established} farms {farms.Count} wheatFarms {farms.Count(f => f.Grows != 2)} barleyFarms {farms.Count(f => f.Grows == 2)} "
            + $"barleyLearned {(w.BarleyLearned ? 1 : 0)} ripened {w.HarvestsRipened} wheatEver {w.WheatEverReaped} "
            + $"pWheat {w.FoodEverProducedOf(Goods.Wheat)} pBarley {w.FoodEverProducedOf(Goods.Barley)} pAll {w.FoodEverProduced} prodLast {w.FoodProducedLastYear} "
            + $"rotation {(int)w.KnowledgeStates[2]}");


        foreach (int gap in new[] { 0, 1, 2 })
        {
            List<int>[] next = Neighbours(bs, gap);

            // the blocks
            var blockOf = new int[bs.Count];
            Array.Fill(blockOf, -1);
            var blocks = new List<List<int>>();
            foreach (B b in burnable)
            {
                if (blockOf[b.Index] >= 0) { continue; }
                List<int> block = Spread(b.Index, next, wellAt, -1);
                foreach (int i in block) { blockOf[i] = blocks.Count; }
                blocks.Add(block);
            }

            var biggest = blocks.OrderByDescending(x => x.Count).First();
            int homeBlockMedian = homes.Count == 0 ? 0 : Median(homes.Select(h => blocks[blockOf[h.Index]].Count));

            // a fire from each hearth: what it takes with no well sparing, and with a well within 6 sparing
            var hearths = bs.Where(b => b.Hearth && b.Burns).ToList();
            var take = new List<(int Bld, int Homes, int People, int Food, int StoreFood)>();
            var takeW = new List<(int Bld, int Homes, int People, int Food, int StoreFood)>();
            foreach (B h in hearths)
            {
                foreach ((var into, int reach) in new[] { (take, -1), (takeW, 6) })
                {
                    List<int> burnt = Spread(h.Index, next, wellAt, reach);
                    into.Add((burnt.Count, burnt.Count(i => bs[i].Home), burnt.Sum(i => PeopleIn(w, bs[i])),
                        burnt.Sum(i => FoodOf(w, bs[i])), burnt.Where(i => bs[i].What == "store").Sum(i => FoodOf(w, bs[i]))));
                }
            }

            string S(List<(int Bld, int Homes, int People, int Food, int StoreFood)> t) => t.Count == 0 ? "- - - - - - -"
                : $"{Median(t.Select(x => x.Bld))} {t.Max(x => x.Bld)} {Median(t.Select(x => x.Homes))} {t.Max(x => x.Homes)} "
                  + $"{t.Max(x => x.People)} {Median(t.Select(x => x.Food))} {t.Max(x => x.Food)}";

            _o.WriteLine($"ZZK {label} gap {gap} blocks {blocks.Count} biggest {biggest.Count} biggestHomes {biggest.Count(i => bs[i].Home)} "
                + $"biggestPeople {biggest.Sum(i => PeopleIn(w, bs[i]))} biggestFood {biggest.Sum(i => FoodOf(w, bs[i]))} homeBlockMed {homeBlockMedian} "
                + $"homesAlone {homes.Count(h => blocks[blockOf[h.Index]].Count == 1)} hearths {hearths.Count} "
                + $"kinds [{string.Join(",", biggest.GroupBy(i => bs[i].Kind).OrderByDescending(x => x.Count()).Select(x => $"{x.Key}:{x.Count()}"))}] "
                + $"| bldMed bldMax homesMed homesMax peopleMax foodMed foodMax: none {S(take)} | well6 {S(takeW)}");
        }
    }

    private static int Median(IEnumerable<int> xs)
    {
        var l = xs.OrderBy(x => x).ToList();
        return l.Count == 0 ? 0 : l[l.Count / 2];
    }

    // ---------------------------------------------------------------
    //  Posed: a fire, a burnt granary, a blight — stepped on
    // ---------------------------------------------------------------

    private void Burn(SimWorld w, B b, bool keep)
    {
        switch (b.Ref)
        {
            case Household h:
                if (!keep) { Empty(w, h.Stockpile); }
                h.HomeClosed = true;
                if (w.HomeFootprintOf(h) is Footprint house)
                {
                    w.RaiseARepairIfNoneFor(BuildingKind.Home, house.Origin, $"the {h.Name} household's house", house.Facing, BuildingRecipe.For(h.HomeKind, w.Config));
                }

                break;
            case StoreBuilding s:
                if (!keep) { Empty(w, s.Store); }
                s.Closed = true;
                w.RaiseARepairIfNoneFor(b.Kind, s.Footprint.Origin, s.Name, s.Facing, BuildingRecipe.For(b.Kind, w.Config));
                break;
            case Workplace x:
                if (!keep) { Empty(w, x.Store); }
                x.Closed = true;
                Release.Invoke(w, new object[] { x });
                w.RaiseARepairIfNoneFor(b.Kind, x.Position, x.Name, x.Facing, BuildingRecipe.For(b.Kind, w.Config));
                break;
            case Library l:
                l.Records.Clear();
                l.Closed = true;
                w.RaiseARepairIfNoneFor(b.Kind, l.Position, l.Name, l.Facing, BuildingRecipe.For(b.Kind, w.Config));
                break;
            case TownHall hall:
                break;
        }

        w.StandingChanged();
    }

    private static void Empty(SimWorld w, Stockpile s)
    {
        for (int id = 0; id < w.GoodsCatalog.Count; id++)
        {
            int n = s[(Goods)id];
            if (n > 0) { s.TryTake((Goods)id, n); }
        }
    }

    private static bool IsClosed(B b) => b.Ref switch
    {
        Household h => h.HomeClosed,
        StoreBuilding s => s.Closed,
        Workplace x => x.Closed,
        Library l => l.Closed,
        _ => false,
    };

    private void Step(string label, SimLoop loop)
    {
        SimWorld w = loop.World;
        SimConfig c = w.Config;
        int years = Env("ZZ_YEARS", 3), gap = Env("ZZ_GAP", 1), wellReach = Env("ZZ_WELL", -1), pct = Env("ZZ_PCT", 100), run = Env("ZZ_RUN", 1);
        bool keep = Environment.GetEnvironmentVariable("ZZ_KEEP") == "1", dry = Environment.GetEnvironmentVariable("ZZ_DRY") == "1";
        Season when = Environment.GetEnvironmentVariable("ZZ_WHEN") == "winter" ? Season.Winter : Season.Summer;
        int alive0 = w.Population, food0 = w.FoodHeldAnywhere(), grain0 = Grain(w), bread0 = w.FoodEverProducedOf(Goods.Bread);
        var dead0 = w.Villagers.Where(v => !v.Alive || v.State == VillagerState.Left).Select(v => v.Id).ToHashSet();
        int burntCount = 0, burntHomes = 0, burntPeople = 0, foodLost = 0, logsLost = 0, woodLost = 0, blighted = 0, ripeAt = 0, blightsDone = 0;
        int homelessWinterDays = 0, reopenedDay = -1, foodMin = int.MaxValue;
        List<B> burnt = new();
        bool posed = Arm is "base" or "blight" or "real" or "realfire", witherDue = false;
        int fireYear = 0, takenInMost = 0, fireDay = -1;
        var takenEver = new HashSet<int>();
        var marksEver = new Dictionary<GridPos, bool>();
        bool builderAtFire = false;
        if (Arm == "realfire")
        {
            bool before = w.Clock.Season is Season.Spring || (w.Clock.Season is Season.Summer && w.Clock.DayOfSeason < w.FireDayThisYear);
            fireYear = before ? w.Clock.Year : w.Clock.Year + 1;
            w.NextDryYear = fireYear;
            w.DryYearToldFor = fireYear;
        }

        int day = 0, blackenedMost = 0;
        string realCrop = "-";
        bool knowsBarley = w.BarleyLearned, rotation = false, dryClash = false;
        if (Arm == "real")
        {
            int year = w.Clock.Season is Season.Spring or Season.Summer ? w.Clock.Year : w.Clock.Year + 1;
            w.NextBlightYear = year;
            w.BlightToldFor = year;
            w.BlightCrop = w.TheCropMostFarmsGrow();
            realCrop = w.Crops[w.BlightCrop]?.Name ?? "?";
            dryClash = w.NextDryYear == year;
            int tech = w.SkillGrownBy(JobKind.Farmer) is SkillRow sk ? w.TechniquesCatalog.FromSkill(sk.Id) : -1;
            rotation = tech >= 0 && w.KnowledgeStates[tech] != KnowledgeState.Unknown;
        }

        Season last = w.Clock.Season;
        for (int t = 0; t < c.TicksPerYear * years; t++)
        {
            loop.StepOnce();
            if (witherDue)
            {
                witherDue = false;
                (int b, int r) = Blight(w, pct, dry);
                blighted += b;
                ripeAt += r;
                blightsDone++;
            }

            blackenedMost = Math.Max(blackenedMost, w.BlightedTiles.Count);
            if (Arm == "realfire")
            {
                if (fireDay < 0 && w.FireDoneFor == fireYear)
                {
                    fireDay = day;
                    builderAtFire = w.ABuilderAtWork();
                }

                foreach (FireMark m in w.FireMarks) { marksEver[m.Site] = m.Scorched; }
                foreach (int k in w.TakenIn.Keys) { takenEver.Add(k); }
                takenInMost = Math.Max(takenInMost, w.TakenIn.Count);
            }
            Season now = w.Clock.Season;
            if (now != last)
            {
                last = now;
                if (!posed && now == when)
                {
                    posed = true;
                    List<B> bs = Buildings(w);
                    if (Arm == "fire")
                    {
                        double[] wellAt = bs.Select(b => WellDistance(w, b)).ToArray();
                        var hearths = bs.Where(b => b.Hearth && b.Burns).ToList();
                        if (hearths.Count > 0)
                        {
                            ulong h = (Stable(label) * 0x9E3779B97F4A7C15UL) ^ 0xBF58476D1CE4E5B9UL;
                            h ^= h >> 31;
                            B start = hearths[(int)(h % (ulong)hearths.Count)];
                            if (Environment.GetEnvironmentVariable("ZZ_START") == "store")
                            {
                                start = hearths.OrderByDescending(x => Spread(x.Index, Neighbours(bs, gap), wellAt, wellReach).Sum(i => FoodOf(w, bs[i]))).First();
                            }

                            burnt = Spread(start.Index, Neighbours(bs, gap), wellAt, wellReach).Select(i => bs[i]).ToList();
                        }
                    }
                    else if (Arm == "granary")
                    {
                        B? store = bs.Where(b => b.What == "store" && b.Burns).OrderByDescending(b => FoodOf(w, b)).FirstOrDefault();
                        if (store is not null) { burnt = new List<B> { store }; }
                    }

                    foreach (B b in burnt)
                    {
                        burntCount++;
                        if (b.Home) { burntHomes++; burntPeople += PeopleIn(w, b); }
                        if (!keep) { foodLost += FoodOf(w, b); logsLost += GoodOf(b, Goods.Logs); woodLost += GoodOf(b, Goods.Firewood); }
                        Burn(w, b, keep);
                    }
                }

                if (Arm == "blight" && now == Season.Fall && blightsDone < run) { witherDue = true; }
            }

            if (w.Tick % (ulong)c.TicksPerDay == 0UL)
            {
                day++;
                foodMin = Math.Min(foodMin, w.FoodHeldAnywhere());
                if (burnt.Count > 0)
                {
                    if (w.Clock.Season == Season.Winter) { homelessWinterDays += burnt.Count(b => b.Home && IsClosed(b)); }
                    if (reopenedDay < 0 && burnt.All(b => !IsClosed(b))) { reopenedDay = day; }
                }
            }
        }

        var died = w.Villagers.Where(v => !v.Alive && v.State != VillagerState.Left && !dead0.Contains(v.Id)).ToList();
        int left = w.Villagers.Count(v => v.State == VillagerState.Left && !dead0.Contains(v.Id));
        _o.WriteLine($"ZZF {label} arm {Arm} when {when} gap {gap} well {wellReach} keep {(keep ? 1 : 0)} pct {pct} dry {(dry ? 1 : 0)} run {run} Y{w.Clock.Year} "
            + $"alive0 {alive0} alive {w.Population} left {left} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} "
            + $"cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} dead {died.Count} burnt {burntCount} burntHomes {burntHomes} burntPeople {burntPeople} "
            + $"foodLost {foodLost} logsLost {logsLost} woodLost {woodLost} still {burnt.Count(IsClosed)} reopenedDay {reopenedDay} homelessWinterDays {homelessWinterDays} "
            + $"blighted {blighted} ripeAt {ripeAt} grain {Grain(w) - grain0} bread {w.FoodEverProducedOf(Goods.Bread) - bread0} food0 {food0} food {w.FoodHeldAnywhere()} "
            + $"foodMin {(foodMin == int.MaxValue ? -1 : foodMin)} eatLast {w.FoodEatenLastYear} "
            + $"builderBurnt {burnt.Count(b => b.Kind == BuildingKind.BuilderHut)} pileBurnt {burnt.Count(b => b.Kind == BuildingKind.Pile)} storeBurnt {burnt.Count(b => b.What == "store")} "
            + $"builders {w.Workplaces.Where(x => x.Kind == JobKind.Builder && !x.IsSite).Sum(x => x.WorkerIds.Count)} startKind {(burnt.Count > 0 ? burnt[0].Kind.ToString() : "-")} "
            + $"homeDead {died.Count(v => burnt.Any(b => b.Ref is Household h && h.Id == v.HouseholdId))}");
        if (Arm == "realfire")
        {
            _o.WriteLine($"ZZX {label} nofire {Environment.GetEnvironmentVariable("ZZ_NOFIRE") ?? "0"} Y{w.Clock.Year} fireYear {fireYear} fireDay {fireDay} "
                + $"builder {(builderAtFire ? 1 : 0)} burnt {marksEver.Count(m => !m.Value)} scorched {marksEver.Count(m => m.Value)} stillMarked {w.FireMarks.Count} "
                + $"takenIn {takenEver.Count} takenInMost {takenInMost} stillTakenIn {w.TakenIn.Count} "
                + $"alive0 {alive0} alive {w.Population} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} "
                + $"cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} dead {died.Count} takenDead {died.Count(v => takenEver.Contains(v.HouseholdId))} "
                + $"food0 {food0} food {w.FoodHeldAnywhere()} fireMoments {w.Moments.Count(m => m.Marks.Contains(MomentMark.Fire))} "
                + $"said {w.Moments.LastOrDefault(m => m.Marks.Contains(MomentMark.Fire))?.Body.Replace(' ', '_') ?? "-"}");
        }

        // Any building fire left unraised at the end: what its site still waits for (D1021).
        foreach (FireMark m in Arm == "realfire" ? w.FireMarks : new List<FireMark>())
        {
            Workplace? site = w.RepairSiteAt(m.Site);
            ConstructionSite? cs = site?.Construction;
            _o.WriteLine($"ZZS {label} at {m.Site.X},{m.Site.Y} scorched {m.Scorched} site {site?.Name.Replace(' ', '_') ?? "-"} workers {site?.WorkerIds.Count ?? -1} "
                + $"work {cs?.WorkDone ?? -1}/{cs?.Recipe.WorkTicks ?? -1} mats {cs?.HasMaterials} "
                + string.Join(" ", cs?.Recipe.Materials.Select(x => $"{x.Goods}:{cs.StillNeeded(x.Goods)}owed/{w.InStores(x.Goods)}held") ?? []));
        }

        _o.WriteLine($"ZZB {label} arm {Arm} noblight {Environment.GetEnvironmentVariable("ZZ_NOBLIGHT") ?? "0"} Y{w.Clock.Year} crop {realCrop} "
            + $"barley {(knowsBarley ? 1 : 0)} rotation {(rotation ? 1 : 0)} dryClash {(dryClash ? 1 : 0)} farms {w.Workplaces.Count(x => x.Kind == JobKind.Farmer && !x.IsSite)} "
            + $"blackened {blackenedMost} alive0 {alive0} alive {w.Population} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} dead {died.Count} "
            + $"grain {Grain(w) - grain0} bread {w.FoodEverProducedOf(Goods.Bread) - bread0} food0 {food0} food {w.FoodHeldAnywhere()} foodMin {(foodMin == int.MaxValue ? -1 : foodMin)} "
            + $"nextBlight {w.NextBlightYear} blightMoments {w.Moments.Count(m => m.Marks.Contains(MomentMark.Blight))}");
    }

    /// <summary>FNV-1a over the label — string.GetHashCode is randomised per process, so it would pick a different hearth each run.</summary>
    private static ulong Stable(string s)
    {
        ulong h = 14695981039346656037UL;
        foreach (char ch in s) { h = (h ^ ch) * 1099511628211UL; }
        return h;
    }

    private static int Grain(SimWorld w) => w.FoodEverProducedOf(Goods.Wheat) + w.FoodEverProducedOf(Goods.Barley);

    /// <summary>The blight at the ripening: pct % of the ripe tiles of the crop with the most ripe tiles wither; with a dry year, half of the rest unwatered.</summary>
    private static (int Withered, int Ripe) Blight(SimWorld w, int pct, bool dry)
    {
        var byCrop = new Dictionary<byte, int>();
        int ripe = 0;
        for (int i = 0; i < w.Map.Tiles.Count; i++)
        {
            if (w.Map.Tiles[i] != Terrain.Ripe) { continue; }
            ripe++;
            byte crop = w.Map.CropAt(w.Zones.PositionOf(i));
            byCrop[crop] = byCrop.GetValueOrDefault(crop) + 1;
        }

        if (byCrop.Count == 0) { return (0, 0); }
        byte struck = byCrop.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
        int withered = 0;
        for (int i = 0; i < w.Map.Tiles.Count; i++)
        {
            if (w.Map.Tiles[i] != Terrain.Ripe) { continue; }
            GridPos p = w.Zones.PositionOf(i);
            ulong h = ((ulong)(uint)i * 0x9E3779B97F4A7C15UL) ^ ((ulong)w.Clock.Year * 0xBF58476D1CE4E5B9UL);
            h ^= h >> 31;
            bool strike = w.Map.CropAt(p) == struck ? (int)(h % 100UL) < pct : dry && !w.IsWatered(p) && (int)(h % 100UL) < 50;
            if (strike)
            {
                w.SetTerrain(p, Terrain.Field);
                withered++;
            }
        }

        return (withered, ripe);
    }

    private void Library(string label, SimLoop loop)
    {
        SimWorld w = loop.World;
        Library? most = w.Libraries.OrderByDescending(l => l.Records.Count).FirstOrDefault();
        if (most is null || most.Records.Count == 0)
        {
            _o.WriteLine($"ZZL {label} libs {w.Libraries.Count} records 0");
            return;
        }

        var before = w.KnowledgeStates.ToArray();
        int records = most.Records.Count;
        var held = most.Records.Select(r => r.TechniqueId).ToList();
        int elsewhere = held.Count(id => w.Libraries.Any(l => !ReferenceEquals(l, most) && l.Holds(id)));
        most.Records.Clear();
        most.Closed = true;
        w.StandingChanged();
        loop.Step(w.Config.TicksPerDay);
        int lost = 0, toKnown = 0;
        for (int id = 0; id < before.Length; id++)
        {
            if (before[id] == KnowledgeState.Established && w.KnowledgeStates[id] == KnowledgeState.Unknown) { lost++; }
            if (before[id] == KnowledgeState.Established && w.KnowledgeStates[id] == KnowledgeState.Known) { toKnown++; }
        }

        _o.WriteLine($"ZZL {label} Y{w.Clock.Year} pop {w.Population} libs {w.Libraries.Count} records {records} heldElsewhere {elsewhere} "
            + $"established {before.Count(s => s == KnowledgeState.Established)} lostToUnknown {lost} stillKnown {toKnown}");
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

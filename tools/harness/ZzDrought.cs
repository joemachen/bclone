using System.Reflection;
using Kith.Sim.Config;
using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1008's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). `specs/drought.md` (W8 piece 1): what a dry year would do to Joe's lived-in villages as the game is built today,
// before a number is typed. Nothing here is the game's way — the dry year is posed from the test side:
//
// ZZ_ARM
//   base    — as built, no dry year;
//   half    — the dry year's harvest at ZZ_PCT % (50) on every field: CropYieldPerTile swapped by reflection from the dry year's
//             Fall turn to six days into Winter (the reap is the only reader that matters — FoodFarmedPerYearAtWorst reads it and
//             nothing calls that), so a farmer reaps every tile and brings home less;
//   wither  — at the dry year's Fall turn, a hashed (100 − ZZ_PCT) % of the ripe tiles wither where they stand (back to Field, the
//             crop id kept — what winter's rot does) unless WATERED: within ZZ_WELL tiles (centre to centre) of a well, or within
//             ZZ_BANK tiles (Chebyshev) of the river. −1 turns either reach off. A withered tile is not reaped, so the farmer's
//             labour is freed — softer than `half`; both are printed.
//   dry     — from the dry year's Spring turn to six days into the Winter of its last year, the harvest at ZZ_CROP %, the woods'
//             forage (gather_yield) at ZZ_FORAGE % and the pasture's hay at ZZ_HAY % (each defaults to ZZ_PCT, hay to 100), by the
//             same reflection swap; ZZ_RUN (1) dry years running. ⚠️ the swap also reaches what the economy derives from those keys
//             for its length (the foragers wanted), so births and departures in a `dry` arm move a little for that reason alone.
// ZZ_YEARS (3) years are stepped from the load; the dry year is the first whose Spring turn comes (a save made on a spring's
// first three days starts it at once — the autosave is Spring, Day 1).
//
// One ZZD line a run, and on the static pass (`ZZ_STATIC=1`, no stepping) one ZZS line a save: people, homes, farms by crop, field
// tiles, wells, the fields within reach of a well / the river at several reaches, food ever produced by source, food held and a
// year's eating, libraries and graduates, the year the first farm and well were raised, and the herd; and one ZZF line a field:
// its tiles, how many lie within 3/4/5/6/8 of its middle (one well there), the nearest well and the river, and whether a well
// fits on its middle tile.
//
//   OnSaves  — ZZ_SAVES (COPIES of Joe's saves); the newest of each folder, or every save with ZZ_ALL=1; lived-in only
//              (Year 2+, 5 people+). ZZ_SHARD=k/n splits the folders across processes.
//   OnEvery  — a fresh founding with a lodge, a fishery and a farm raised free (ZzOutside's well-fed case), the dry year at
//              ZZ_DRYAT (years from the founding), ZZ_YEARS (ZZ_DRYAT + 3) stepped; seeds ZZ_SEEDS (1–24).
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzDrought --logger "console;verbosity=detailed"`; delete.
public sealed class ZzDrought
{
    private readonly ITestOutputHelper _o;

    public ZzDrought(ITestOutputHelper o) => _o = o;

    private static readonly FieldInfo ConfigField =
        typeof(SimWorld).GetField("<Config>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("SimWorld.Config has no backing field to swap");

    private static string Arm => Environment.GetEnvironmentVariable("ZZ_ARM") ?? "base";
    private static int Pct => int.Parse(Environment.GetEnvironmentVariable("ZZ_PCT") ?? "50");
    private static int CropPct => int.Parse(Environment.GetEnvironmentVariable("ZZ_CROP") ?? $"{Pct}");
    private static int ForagePct => int.Parse(Environment.GetEnvironmentVariable("ZZ_FORAGE") ?? $"{Pct}");
    private static int HayPct => int.Parse(Environment.GetEnvironmentVariable("ZZ_HAY") ?? "100");
    private static int WellReach => int.Parse(Environment.GetEnvironmentVariable("ZZ_WELL") ?? "-1");
    private static int BankReach => int.Parse(Environment.GetEnvironmentVariable("ZZ_BANK") ?? "-1");

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder, string file)
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null || file == "none") { return; }
        SaveOpened opened;
        try { opened = SaveFile.Open(file, ShippedConfig.Load()); }
        catch (Exception e) { _o.WriteLine($"ZZX {folder} {e.GetType().Name}"); return; }
        if (opened.Loop is null) { _o.WriteLine($"ZZX {folder} refused"); return; }
        SimWorld w = opened.Loop.World;
        if (w.Clock.Year < 2 || w.Population < 5) { return; }
        string label = $"{folder}/{Path.GetFileNameWithoutExtension(file)}";
        if (Environment.GetEnvironmentVariable("ZZ_STATIC") == "1")
        {
            _o.WriteLine("ZZS " + Static(label, w));
            foreach (string f in Farms(label, w)) { _o.WriteLine("ZZF " + f); }
            return;
        }

        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "3");
        Measure(label, opened.Loop, years, dryFrom: 0UL);
    }

    /// <summary>
    /// ⭐ D1011's step 5 — drought AS BUILT on his saves: `ZZ_REAL=on` the shipped data, `off` with `drought_after_harvests` 0, stepped
    /// `ZZ_YEARS` (10). One ZZR line a save: people, starved, grain reaped, the dry years told, the tiles withered and the ripe
    /// tiles at those ripenings, the farms' tiles out of reach, the food held at the end.
    /// </summary>
    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSavesReal(string folder, string file)
    {
        string? arm = Environment.GetEnvironmentVariable("ZZ_REAL");
        if (arm is null || file == "none") { return; }
        SimConfig config = ShippedConfig.Load();
        if (arm == "off") { config = config with { DroughtAfterHarvests = 0 }; }
        SaveOpened opened;
        try { opened = SaveFile.Open(file, config); }
        catch (Exception e) { _o.WriteLine($"ZZX {folder} {e.GetType().Name}"); return; }
        if (opened.Loop is null) { return; }
        SimLoop loop = opened.Loop;
        SimWorld w = loop.World;
        if (w.Clock.Year < 2 || w.Population < 5) { return; }
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? "10");
        int alive0 = w.Population, grain0 = Grain(w);
        var dead0 = w.Villagers.Where(v => !v.Alive).Select(v => v.Id).ToHashSet();
        int withered = 0, ripeInDry = 0, told = 0, lastTold = 0;
        var dryYears = new List<int>();
        Season last = w.Clock.Season;
        for (int t = 0; t < w.Config.TicksPerYear * years; t++)
        {
            loop.StepOnce();
            if (w.DryYearToldFor != lastTold) { told++; lastTold = w.DryYearToldFor; }
            if (w.Clock.Season != last)
            {
                last = w.Clock.Season;
            }
            else if (last == Season.Fall && w.Clock.DayOfSeason == 1 && w.Tick % (ulong)w.Config.TicksPerDay == 1UL && w.WitheredTiles.Count > 0
                && !dryYears.Contains(w.Clock.Year))
            {
                dryYears.Add(w.Clock.Year);
                withered += w.WitheredTiles.Count;
                ripeInDry += w.Map.Tiles.Count(x => x == Terrain.Ripe);
            }
        }

        var died = w.Villagers.Where(v => !v.Alive && v.State != VillagerState.Left && !dead0.Contains(v.Id)).ToList();
        _o.WriteLine($"ZZR {folder} arm {arm} Y{w.Clock.Year} alive0 {alive0} alive {w.Population} starved {died.Count(v => v.CauseOfDeath == CauseOfDeath.Starvation)} "
            + $"dead {died.Count} grain {Grain(w) - grain0} told {told} dryYears {dryYears.Count} withered {withered} ripeLeft {ripeInDry} "
            + $"ripened {w.HarvestsRipened} next {w.NextDryYear} held {w.FoodHeldAnywhere()} wells {w.Wells.Count}");
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void OnEvery(int seed)
    {
        if (Environment.GetEnvironmentVariable("ZZ_EVERY") != "1") { return; }
        int dryAt = int.Parse(Environment.GetEnvironmentVariable("ZZ_DRYAT") ?? "5");
        int years = int.Parse(Environment.GetEnvironmentVariable("ZZ_YEARS") ?? $"{dryAt + 3}");
        SimConfig shipped = ShippedConfig.Load() with { Seed = (ulong)seed };
        SimLoop loop = SimFactory.CreatePhase0(shipped, new Kith.Sim.Logging.InMemoryLogSink());
        SimWorld world = loop.World;
        ColdStartTests.PlayTheOpening(world);
        HuntingTests.RaiseALodgeFor(world);
        FishingTests.RaiseAFishery(world);
        Workplace farm = FarmFixtures.RaiseAFarm(world);
        FarmFixtures.GiveItGround(world, farm, 3);
        Measure($"every{seed}", loop, years, dryFrom: (ulong)(shipped.TicksPerYear * dryAt), markAt: 3);
    }

    private void Measure(string label, SimLoop loop, int years, ulong dryFrom, int markAt = 0)
    {
        SimWorld world = loop.World;
        SimConfig shipped = world.Config;
        int perYear = shipped.TicksPerYear, perDay = shipped.TicksPerDay;
        ulong t0 = world.Tick;
        int alive0 = world.Population;
        var known = world.Villagers.Select(v => v.Id).ToHashSet();
        var dead0 = world.Villagers.Where(v => !v.Alive || v.State == VillagerState.Left).Select(v => v.Id).ToHashSet();
        string stat = Static(label, world);

        int bread0 = world.FoodEverProducedOf(Goods.Bread), head0 = Herd(world);
        int grain0 = -1, grainDry = 0, withered = 0, ripeAtDry = 0, wateredRipe = 0, forage0 = -1, forageDry = 0;
        int foodAtDryFall = -1, foodAtDryWinter = -1, foodAtNextSpring = -1, foodAtNextSummer = -1, foodMin = int.MaxValue, runDownMost = 0;
        int dryYear = -1, lastDryYear = -1;
        int run = int.Parse(Environment.GetEnvironmentVariable("ZZ_RUN") ?? "1");
        bool swapped = false, witherDue = false;
        ulong swapOffAt = 0;
        Season last = world.Clock.Season;

        // a save made on a spring's first days starts its dry year at once (the autosave is Spring, Day 1)
        if (dryFrom == 0UL && world.Clock.Season == Season.Spring && world.Clock.DayOfSeason <= 3)
        {
            StartTheDryYear();
        }

        void StartTheDryYear()
        {
            dryYear = world.Clock.Year;
            lastDryYear = dryYear + run - 1;
            grain0 = Grain(world);
            forage0 = world.FoodEverProducedOf(Goods.Produce);
            if (Arm == "dry")
            {
                ConfigField.SetValue(world, shipped with
                {
                    CropYieldPerTile = Math.Max(1, shipped.CropYieldPerTile * CropPct / 100),
                    GatherYield = Math.Max(1, shipped.GatherYield * ForagePct / 100),
                    HayPerTile = Math.Max(1, shipped.HayPerTile * HayPct / 100),
                });
                swapped = true;
            }
        }

        for (int t = 0; t < perYear * years; t++)
        {
            if (markAt > 0 && t == perYear * markAt)
            {
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Granary, world.Map.FoundingSite, 8);
                ColdStartTests.MarkSomewhereNear(world, BuildingKind.Warehouse, world.Map.FoundingSite, 8);
            }

            loop.StepOnce();

            // ⛔ The crops ripen in the step that STARTS on the Fall turn (systems see the tick before it advances, HANDOFF trap
            // D964), so the ripe tiles are counted and withered one step after the turn is seen.
            if (witherDue)
            {
                witherDue = false;
                for (int i = 0; i < world.Map.Tiles.Count; i++)
                {
                    if (world.Map.Tiles[i] == Terrain.Ripe) { ripeAtDry++; }
                }

                if (Arm == "wither")
                {
                    (int wi, int wa) = Wither(world, Pct);
                    withered += wi;
                    wateredRipe += wa;
                }
            }

            Season now = world.Clock.Season;
            if (now != last)
            {
                int y = world.Clock.Year;
                if (now == Season.Spring && dryYear < 0 && world.Tick - t0 >= dryFrom)
                {
                    StartTheDryYear();
                }
                else if (now == Season.Fall && dryYear >= 0 && y <= lastDryYear)
                {
                    if (y == dryYear) { foodAtDryFall = world.FoodHeldAnywhere(); }
                    witherDue = true;
                    if (Arm == "half" && !swapped)
                    {
                        ConfigField.SetValue(world, shipped with { CropYieldPerTile = Math.Max(1, shipped.CropYieldPerTile * Pct / 100) });
                        swapped = true;
                    }
                }
                else if (now == Season.Winter && dryYear >= 0 && y == lastDryYear)
                {
                    foodAtDryWinter = world.FoodHeldAnywhere();
                    swapOffAt = world.Tick + (ulong)(perDay * 6);
                }
                else if (now == Season.Spring && dryYear >= 0 && y > lastDryYear && foodAtNextSpring < 0)
                {
                    foodAtNextSpring = world.FoodHeldAnywhere();
                }
                else if (now == Season.Summer && foodAtNextSpring >= 0 && foodAtNextSummer < 0)
                {
                    foodAtNextSummer = world.FoodHeldAnywhere();
                }

                last = now;
            }

            if (swapOffAt > 0 && world.Tick >= swapOffAt)
            {
                grainDry = Grain(world) - grain0;
                forageDry = world.FoodEverProducedOf(Goods.Produce) - forage0;
                if (swapped) { ConfigField.SetValue(world, shipped); swapped = false; }
                swapOffAt = 0;
            }

            if (dryYear >= 0 && world.Tick % (ulong)perDay == 0UL)
            {
                foodMin = Math.Min(foodMin, world.FoodHeldAnywhere());
                runDownMost = Math.Max(runDownMost, world.RunDownCount());
            }
        }

        var died = world.Villagers.Where(v => !v.Alive && v.State != VillagerState.Left && !dead0.Contains(v.Id)).ToList();
        var starved = died.Where(v => v.CauseOfDeath == CauseOfDeath.Starvation).ToList();
        int left = world.Villagers.Count(v => v.State == VillagerState.Left && !dead0.Contains(v.Id));
        int born = world.Villagers.Count(v => !known.Contains(v.Id) && v.AgeYears <= years);
        _o.WriteLine($"ZZD {label} arm {Arm} pct {Pct} crop {CropPct} forage {ForagePct} hay {HayPct} run {run} well {WellReach} bank {BankReach} dryY {dryYear} ripe {ripeAtDry} withered {withered} "
            + $"watered {wateredRipe} grainDry {grainDry} forageDry {forageDry} alive0 {alive0} alive {world.Population} born {born} left {left} "
            + $"starved {starved.Count} starvedKids {starved.Count(v => v.LifeStage == LifeStage.Child)} "
            + $"starvedElders {starved.Count(v => v.LifeStage == LifeStage.Elder)} cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} "
            + $"old {died.Count(v => v.CauseOfDeath == CauseOfDeath.OldAge)} otherDead {died.Count(v => v.CauseOfDeath is not (CauseOfDeath.Starvation or CauseOfDeath.Cold or CauseOfDeath.OldAge))} "
            + $"foodDryFall {foodAtDryFall} foodDryWinter {foodAtDryWinter} foodSpring {foodAtNextSpring} foodSummer {foodAtNextSummer} "
            + $"foodMin {(foodMin == int.MaxValue ? -1 : foodMin)} rundownMost {runDownMost} bread {world.FoodEverProducedOf(Goods.Bread) - bread0} "
            + $"head0 {head0} head {Herd(world)} | {stat}");
    }

    private static int Herd(SimWorld w) => w.Workplaces.Where(x => !x.IsSite).Sum(x => x.HerdHead);

    private static int Grain(SimWorld w) => w.FoodEverProducedOf(Goods.Wheat) + w.FoodEverProducedOf(Goods.Barley);

    /// <summary>The dry year at the Fall turn: unwatered ripe tiles wither on a hash, (100 − keep) % of them.</summary>
    private static (int Withered, int Watered) Wither(SimWorld world, int keepPct)
    {
        var wells = world.Wells.Where(x => !x.Closed).Select(x => x.Tile).ToList();
        int withered = 0, watered = 0;
        for (int i = 0; i < world.Map.Tiles.Count; i++)
        {
            if (world.Map.Tiles[i] != Terrain.Ripe) { continue; }
            GridPos p = world.Zones.PositionOf(i);
            if (Watered(world, p, wells, WellReach, BankReach)) { watered++; continue; }
            ulong h = (ulong)(uint)i * 0x9E3779B97F4A7C15UL ^ (ulong)world.Clock.Year * 0xBF58476D1CE4E5B9UL;
            h ^= h >> 31;
            if ((int)(h % 100UL) >= keepPct)
            {
                world.SetTerrain(p, Terrain.Field);
                withered++;
            }
        }

        return (withered, watered);
    }

    private static bool Watered(SimWorld world, GridPos p, List<GridPos> wells, int wellReach, int bankReach)
    {
        if (wellReach >= 0)
        {
            foreach (GridPos w in wells)
            {
                int dx = w.X - p.X, dy = w.Y - p.Y;
                if (dx * dx + dy * dy <= wellReach * wellReach) { return true; }
            }
        }

        return bankReach >= 0 && WaterWithin(world, p, bankReach);
    }

    private static bool WaterWithin(SimWorld world, GridPos p, int reach)
    {
        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                var q = new GridPos(p.X + dx, p.Y + dy);
                if (world.Map.Contains(q) && world.Map.TerrainAt(q) == Terrain.Water) { return true; }
            }
        }

        return false;
    }

    /// <summary>Each farm's field: its tiles, and how many lie within r of the field's middle — one well there, at each reach.</summary>
    private static IEnumerable<string> Farms(string label, SimWorld w)
    {
        var byOwner = new Dictionary<int, List<GridPos>>();
        for (int i = 0; i < w.Map.Tiles.Count; i++)
        {
            if (w.Map.Tiles[i] is not (Terrain.Field or Terrain.Sown or Terrain.Ripe)) { continue; }
            GridPos p = w.Zones.PositionOf(i);
            int owner = w.Zones.WorkGroundOwner(p);
            if (!byOwner.TryGetValue(owner, out var list)) { byOwner[owner] = list = new List<GridPos>(); }
            list.Add(p);
        }

        var wells = w.Wells.Where(x => !x.Closed).Select(x => x.Tile).ToList();
        foreach ((int owner, List<GridPos> tiles) in byOwner.OrderBy(kv => kv.Key))
        {
            int cx = (int)Math.Round(tiles.Average(p => p.X)), cy = (int)Math.Round(tiles.Average(p => p.Y));
            int Cover(int r) => tiles.Count(p => (p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy) <= r * r);
            int nearestWell = wells.Count == 0 ? -1 : wells.Min(q => (int)Math.Round(Math.Sqrt((q.X - cx) * (q.X - cx) + (q.Y - cy) * (q.Y - cy))));
            int bank = -1;
            for (int r = 0; r <= 12 && bank < 0; r++)
            {
                if (tiles.Any(p => WaterWithin(w, p, r))) { bank = r; }
            }

            yield return $"F {label} owner {owner} tiles {tiles.Count} r3 {Cover(3)} r4 {Cover(4)} r5 {Cover(5)} r6 {Cover(6)} r8 {Cover(8)} "
                + $"wellFromMiddle {nearestWell} bankFromField {bank} wellFitsMiddle {(w.CanBuildAt(BuildingKind.Well, new GridPos(cx, cy)).Allowed ? 1 : 0)} "
                + $"wellFitsAny {tiles.Count(p => w.CanBuildAt(BuildingKind.Well, p).Allowed)}";
        }
    }

    private static string Static(string label, SimWorld w)
    {
        int perYear = w.Config.TicksPerYear;
        var farms = w.Workplaces.Where(x => x.Kind == JobKind.Farmer && !x.IsSite).ToList();
        var wells = w.Wells.Where(x => !x.Closed).Select(x => x.Tile).ToList();
        var fields = new List<GridPos>();
        int wheatTiles = 0, barleyTiles = 0;
        for (int i = 0; i < w.Map.Tiles.Count; i++)
        {
            if (w.Map.Tiles[i] is not (Terrain.Field or Terrain.Sown or Terrain.Ripe)) { continue; }
            GridPos p = w.Zones.PositionOf(i);
            fields.Add(p);
            byte crop = w.Map.CropAt(p);
            if (crop == 0) { continue; }
            if (w.Crops.GoodOf(crop) == Goods.Barley) { barleyTiles++; } else { wheatTiles++; }
        }

        int Near(int well, int bank) => fields.Count(p => Watered(w, p, wells, well, bank));
        string F(Goods g) => w.FoodEverProducedOf(g).ToString();
        int other = w.FoodEverProduced - new[] { Goods.Wheat, Goods.Barley, Goods.Produce, Goods.Fish, Goods.Meat, Goods.Bread }
            .Sum(g => w.FoodEverProducedOf(g));
        string Year(ulong? tick) => tick is ulong t ? $"{(double)t / perYear:0.0}" : "-";
        ulong? firstFarm = farms.Count == 0 ? null : farms.Min(f => f.RaisedAtTick);
        ulong? firstWell = w.Wells.Count == 0 ? null : w.Wells.Min(x => x.RaisedAtTick);
        int grads = w.Villagers.Count(v => v.Alive && w.Config.SchoolTermTicks > 0 && v.SchoolTicks * 2 >= w.Config.SchoolTermTicks);
        return $"S {label} Y{w.Clock.Year} {w.Clock.Season} pop {w.Population} most {w.MostEverAlive} homes {w.Households.Count(h => h.HomeTile is not null && w.LivingMembersOf(h) > 0)} "
            + $"farms {farms.Count} wheatFarms {farms.Count(f => f.Grows != 2)} barleyFarms {farms.Count(f => f.Grows == 2)} barleyLearned {(w.BarleyLearned ? 1 : 0)} "
            + $"fields {fields.Count} wheatT {wheatTiles} barleyT {barleyTiles} wells {wells.Count} "
            + $"w3 {Near(3, -1)} w5 {Near(5, -1)} w8 {Near(8, -1)} w12 {Near(12, -1)} b1 {Near(-1, 1)} b2 {Near(-1, 2)} b4 {Near(-1, 4)} "
            + $"w5b1 {Near(5, 1)} w5b2 {Near(5, 2)} w8b2 {Near(8, 2)} "
            + $"pWheat {F(Goods.Wheat)} pBarley {F(Goods.Barley)} pForage {F(Goods.Produce)} pFish {F(Goods.Fish)} pMeat {F(Goods.Meat)} "
            + $"pBread {F(Goods.Bread)} pOther {other} pAll {w.FoodEverProduced} prodLast {w.FoodProducedLastYear} eatLast {w.FoodEatenLastYear} "
            + $"held {w.FoodHeldAnywhere()} libs {w.Libraries.Count} grads {grads} firstFarm {Year(firstFarm)} firstWell {Year(firstWell)} "
            + $"wheatEver {w.WheatEverReaped} herd {Herd(w)}";
    }

    public static IEnumerable<object[]> Saves()
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return new[] { new object[] { "none", "none" } }; }
        bool all = Environment.GetEnvironmentVariable("ZZ_ALL") == "1";
        var dirs = Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal).ToList();
        if (Environment.GetEnvironmentVariable("ZZ_SHARD") is string shard)
        {
            int k = int.Parse(shard.Split('/')[0]), n = int.Parse(shard.Split('/')[1]);
            dirs = dirs.Where((_, i) => i % n == k).ToList();
        }

        var rows = new List<object[]>();
        foreach (string d in dirs)
        {
            var files = Directory.GetFiles(d, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).ToList();
            foreach (string f in all ? files : files.Take(1))
            {
                rows.Add(new object[] { Path.GetFileName(d), f });
            }
        }

        return rows.Count == 0 ? new[] { new object[] { "none", "none" } } : rows;
    }

    public static IEnumerable<object[]> Seeds()
    {
        IEnumerable<int> seeds = Enumerable.Range(1, 24);
        if (Environment.GetEnvironmentVariable("ZZ_SEEDS") is string listed)
        {
            seeds = listed.Split(',').Select(int.Parse);
        }

        return seeds.Select(s => new object[] { s });
    }
}

using Kith.Sim.Core;
using Kith.Sim.Persistence;
using Kith.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Kith.Sim.Tests;

// ⛔ D1044's MEASUREMENT HARNESS — kept in tools/harness/, COPIED into tests/Kith.Sim.Tests/ to run and DELETED from there before
// any commit (D420). `specs/warm-clothing.md §7` step 6: W10 as BUILT, on COPIES of Joe's saves — D1037 posed the wool coat
// (ZzWool); this runs the real thing, the player's one act included.
//
// OnSaves — ZZ_SAVES (copies, `cp -rp`), the newest save of each folder, lived-in only. ZZ_ARM:
//   noclick — as loaded: nothing picked and no order, so no sheep are bought;
//   click   — the player's act (D1046): every standing, fenced, empty barn set to keep sheep (its card's Keep: sheep), and the
//             post's order for sheep set to their pastures' room (the post's window, *sheep: buy up to N*), at the load.
//   sell / clicksell — the second act, a third of what either river neighbour wants put up for sale at the post (`Sell`),
//             without / with the click. (Until D1050: the hills' wants only, and the click was the pick alone — the barn asked.)
//   Stepped ZZ_YEARS (6). One ZZR line a save: the first sheep (when, how many), head at the end, fleeces ever held, wool coats
//   sewn and worn (grown / children — must be 0), leather coats worn, get-warm crossings a year, cold deaths, boats, the hills'
//   sheep. Then a ZZY line a year: crossings, the grown in wool at the year's winter.
// Label — ZZ_SRC (a COPY of a save) and ZZ_DST: the click, then stepped until sheep have landed, a coat's worth of wool has been
//   the first wool coats sewn, and it is the first day of autumn — a winter coming — and written to ZZ_DST (`ZZ_MAXYEARS`, 10, to give up).
//
// Copy in; `dotnet test tests/Kith.Sim.Tests -c Release --filter ZzWoolReal --logger "console;verbosity=detailed"`; delete.
public sealed class ZzWoolReal
{
    private const int Sheep = 1;
    private readonly ITestOutputHelper _o;

    public ZzWoolReal(ITestOutputHelper o) => _o = o;

    private static string Arm => Environment.GetEnvironmentVariable("ZZ_ARM") ?? "noclick";
    private static int Env(string name, int fallback) => int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : fallback;

    private static int Click(SimWorld w)
    {
        int picked = 0, room = 0;
        foreach (Workplace barn in w.Workplaces.Where(x => x is { Kind: JobKind.Herdsman, IsSite: false, FenceStands: true, HerdHead: 0 }))
        {
            if (w.SetHerdKind(barn, Sheep).Allowed)
            {
                picked++;
                room += w.PastureFor(barn);
            }
        }

        if (picked > 0 && !w.SetTradeBuyHead(room, Sheep).Allowed)
        {
            throw new InvalidOperationException("the sheep order was refused with a sheep barn picked");
        }

        return picked;
    }

    /// <summary>The second act (clicksell, and the labelled save): a keep at two thirds of what is held on every good the hills want, so
    /// the merchants carry the rest to the post for sale — the boat pays only from what is for sale there (call 2, D595).</summary>
    private static string Sell(SimWorld w)
    {
        var said = new List<string>();
        foreach (MaterialCost want in w.Config.Neighbours[0].Wants.Concat(w.Config.Neighbours[1].Wants).DistinctBy(m => m.Goods))
        {
            int held = w.InStores(want.Goods);
            if (held >= 30)
            {
                w.TradeKeep.Set(want.Goods, held * 2 / 3);
                said.Add($"{w.GoodsCatalog.NameOf(want.Goods)} keep {held * 2 / 3} of {held}");
            }
        }

        return string.Join(", ", said);
    }

    private static int SheepHead(SimWorld w) =>
        w.Workplaces.Where(x => x.Kind == JobKind.Herdsman && !x.IsSite && x.HerdKind == Sheep).Sum(x => x.HerdHead);

    [Theory]
    [MemberData(nameof(Saves))]
    public void OnSaves(string folder, string file)
    {
        if (Environment.GetEnvironmentVariable("ZZ_SAVES") is null || file == "none") { return; }
        SaveOpened opened;
        try { opened = SaveFile.Open(file, ShippedConfig.Load()); }
        catch (Exception e) { _o.WriteLine($"ZZX {folder} {e.GetType().Name}"); return; }
        if (opened.Loop is null) { _o.WriteLine($"ZZX {folder} refused"); return; }
        SimLoop loop = opened.Loop;
        SimWorld w = loop.World;
        if (w.Clock.Year < 2 || w.Population < 5) { return; }
        string label = folder.Replace(' ', '_');
        int picked = Arm is "click" or "clicksell" ? Click(w) : 0;
        if (Arm is "clicksell" or "sell") { _o.WriteLine($"ZZT {label} {Sell(w)}"); }

        int years = Env("ZZ_YEARS", 6);
        int warnAt = w.Config.ExposureThreshold * w.Config.SeekShelterPercent / 100;
        int y0 = w.Clock.Year, alive0 = w.Population;
        var dead0 = w.Villagers.Where(v => !v.Alive || v.State == VillagerState.Left).Select(v => v.Id).ToHashSet();
        string firstSheep = "never";
        int firstHead = 0, crossings = 0, childrenInWool = 0, woolSewn = 0, prevWoolCoatsHeld = w.InStores(Goods.WoolCoat);
        var byYear = new SortedDictionary<int, (int Crossings, int GrownInWool, int Grown)>();
        var cold = new Dictionary<int, int>();
        int boats0 = w.BoatsEverCame;
        for (int t = 0; t < w.Config.TicksPerYear * years; t++)
        {
            cold.Clear();
            foreach (Villager v in w.Villagers.Where(v => v.Alive))
            {
                cold[v.Id] = v.Cold;
            }

            int coatsBefore = w.InStores(Goods.WoolCoat) + w.Villagers.Count(v => v.Alive && v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat);
            loop.StepOnce();
            int coatsAfter = w.InStores(Goods.WoolCoat) + w.Villagers.Count(v => v.Alive && v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat);
            woolSewn += Math.Max(0, coatsAfter - coatsBefore);

            int year = w.Clock.Year;
            (int c, int g, int n) = byYear.TryGetValue(year, out var r) ? r : (0, 0, 0);
            foreach (Villager v in w.Villagers)
            {
                if (!v.Alive || !cold.TryGetValue(v.Id, out int before)) { continue; }
                if (before < warnAt && v.Cold >= warnAt)
                {
                    crossings++;
                    c++;
                }

                if (v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat && v.AgeYears < w.Config.AdultAge)
                {
                    childrenInWool++;
                }
            }

            if (w.Clock.IsWinter && w.Clock.DayOfSeason == 1 && t % w.Config.TicksPerDay == 0)
            {
                var grown = w.Villagers.Where(v => v.Alive && v.AgeYears >= w.Config.AdultAge).ToList();
                (g, n) = (grown.Count(v => v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat), grown.Count);
            }

            byYear[year] = (c, g, n);
            if (firstSheep == "never" && SheepHead(w) > 0)
            {
                (firstSheep, firstHead) = (w.Clock.ToString()!.Replace(' ', '_'), SheepHead(w));
            }
        }

        var died = w.Villagers.Where(v => !v.Alive && v.State != VillagerState.Left && !dead0.Contains(v.Id)).ToList();
        var alive = w.Villagers.Where(v => v.Alive).ToList();
        _o.WriteLine($"ZZR {label} arm {Arm} picked {picked} Y{y0}->Y{w.Clock.Year} alive0 {alive0} alive {w.Population} "
            + $"firstSheep {firstSheep} firstHead {firstHead} sheepNow {SheepHead(w)} woolEver {w.WoolEverHeld} woolHeld {w.InStores(Goods.Wool)} "
            + $"woolSewn {woolSewn} woolCoatsHeld {w.InStores(Goods.WoolCoat)} inWool {alive.Count(v => v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat)} "
            + $"inLeather {alive.Count(v => v.CoatDays > 0 && v.CoatGood == Goods.Clothing)} childrenInWoolTicks {childrenInWool} "
            + $"warm {crossings} cold {died.Count(v => v.CauseOfDeath == CauseOfDeath.Cold)} dead {died.Count} boats {w.BoatsEverCame - boats0} "
            + $"hillsSheep {w.NeighbourStocks[0].HeadOf(Sheep)} lowlandsSheep {w.NeighbourStocks[1].HeadOf(Sheep)} order {w.TradeBuyHeadOf(Sheep)} known {(w.WoolIsKnown() ? 1 : 0)}");
        foreach ((int year, (int c, int g, int n)) in byYear)
        {
            _o.WriteLine($"ZZY {label} arm {Arm} Y{year} warm {c} grownInWool {g}/{n}");
        }
    }

    [Fact]
    public void Label()
    {
        if (Environment.GetEnvironmentVariable("ZZ_SRC") is not string src || Environment.GetEnvironmentVariable("ZZ_DST") is not string dst) { return; }
        SaveOpened opened = SaveFile.Open(src, ShippedConfig.Load());
        SimLoop loop = opened.Loop ?? throw new InvalidOperationException($"refused: {opened.Refusal} / {opened.Detail}");
        SimWorld w = loop.World;
        _o.WriteLine($"ZZS {w.Name} {w.Clock}: picked {Click(w)} barn(s) for sheep; for sale: {Sell(w)}");
        int cap = w.Config.TicksPerYear * Env("ZZ_MAXYEARS", 10);
        for (int t = 0; t < cap; t++)
        {
            loop.StepOnce();
            bool woolCoats = w.InStores(Goods.WoolCoat) > 0 || w.Villagers.Any(v => v.Alive && v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat);
            if (SheepHead(w) > 0 && woolCoats && w.Clock.Season == Season.Fall
                && w.Clock.DayOfSeason == 1 && w.Tick % (ulong)w.Config.TicksPerDay == 0)
            {
                var doc = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture), opened.Header.ShareCode);
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                SaveFile.Write(dst, doc);
                var grown = w.Villagers.Where(v => v.Alive && v.AgeYears >= w.Config.AdultAge).ToList();
                _o.WriteLine($"ZZS wrote {dst}: {w.Name} {w.Clock}; sheep {SheepHead(w)}, wool held {w.InStores(Goods.Wool)}, wool ever {w.WoolEverHeld}, "
                    + $"wool coats held {w.InStores(Goods.WoolCoat)}, grown in wool {grown.Count(v => v.CoatDays > 0 && v.CoatGood == Goods.WoolCoat)}/{grown.Count}");
                foreach (Workplace barn in w.Workplaces.Where(x => x.Kind == JobKind.Herdsman && !x.IsSite))
                {
                    _o.WriteLine($"ZZS {barn.Name}: {w.SayTheHerd(barn)}");
                }

                foreach (Workplace shop in w.Workplaces.Where(x => x.Kind == JobKind.Tailor && !x.IsSite))
                {
                    _o.WriteLine($"ZZS {shop.Name}: {w.SayWhichCoat(shop) ?? "(says nothing)"}");
                }

                return;
            }
        }

        _o.WriteLine($"ZZS gave up at {w.Clock}: sheep {SheepHead(w)}, wool ever {w.WoolEverHeld}");
    }

    /// <summary>
    /// D1050's labelled save for Joe to buy sheep by hand: ZZ_BOAT_SRC (a COPY) → ZZ_BOAT_DST. His fenced barns picked for sheep and
    /// goods put up for sale (`Sell`) — but **no order**, which is his to set — then stepped until a boat carrying sheep has just come
    /// into view and what is for sale would pay for some: he opens the post's window, reads *It carries … sheep*, sets
    /// *sheep: buy up to N*, and the boat docks days later.
    /// </summary>
    [Fact]
    public void LabelABoat()
    {
        if (Environment.GetEnvironmentVariable("ZZ_BOAT_SRC") is not string src || Environment.GetEnvironmentVariable("ZZ_BOAT_DST") is not string dst) { return; }
        var log = new Kith.Sim.Logging.InMemoryLogSink(Kith.Sim.Logging.LogLevel.Info);
        SaveOpened opened = SaveFile.Open(src, ShippedConfig.Load(), log);
        SimLoop loop = opened.Loop ?? throw new InvalidOperationException($"refused: {opened.Refusal} / {opened.Detail}");
        SimWorld w = loop.World;
        int picked = 0;
        foreach (Workplace barn in w.Workplaces.Where(x => x is { Kind: JobKind.Herdsman, IsSite: false, FenceStands: true, HerdHead: 0 }))
        {
            picked += w.SetHerdKind(barn, Sheep).Allowed ? 1 : 0;
        }

        _o.WriteLine($"ZZB {w.Name} {w.Clock}: picked {picked} barn(s) for sheep, no order; for sale: {Sell(w)}");
        int cap = w.Config.TicksPerYear * Env("ZZ_MAXYEARS", 12);
        for (int t = 0; t < cap; t++)
        {
            loop.StepOnce();
            if (w.Boat is not TradeBoat boat || w.Tick != boat.AppearsAtTick + 1)
            {
                continue;
            }

            int n = boat.NeighbourId, carried = w.CargoOf(boat).Head[Sheep];
            long credit = 0;
            if (w.Workplaces.FirstOrDefault(x => x is { Kind: JobKind.Merchant, IsSite: false }) is Workplace p && w.PostStoreOf(p) is StoreBuilding post)
            {
                for (int g = 0; g < w.GoodsCatalog.Count; g++)
                {
                    if (w.TradeKeep.For((Goods)g) is not null && w.OfferOf(n, (Goods)g) is int o && o > 0)
                    {
                        credit += (long)Math.Min(post.Store[(Goods)g], w.Config.TradeBoatHold) * o;
                    }
                }
            }

            int ask = w.AskOfAnimals(n, Sheep) ?? int.MaxValue;
            _o.WriteLine($"ZZB {w.Clock} a boat from {w.NeighbourName(n)}: {carried} sheep aboard, credit {credit}, a sheep {ask}");
            if (carried > 0 && credit >= ask)
            {
                var doc = SaveGame.Capture(loop, opened.Header!.Build, DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture), opened.Header.ShareCode);
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                SaveFile.Write(dst, doc);
                _o.WriteLine($"ZZB wrote {dst}: {w.Name} {w.Clock}; docks in {(boat.DocksAtTick - w.Tick) / (ulong)w.Config.TicksPerDay} days ({boat.DocksAtTick - w.Tick} ticks, {w.Config.TicksPerDay} a day); pays for about {credit / ask}");
                foreach (Workplace barn in w.Workplaces.Where(x => x.Kind == JobKind.Herdsman && !x.IsSite))
                {
                    _o.WriteLine($"ZZB {barn.Name}: {w.SayTheHerd(barn)}");
                }

                foreach (var e in log.Entries.Where(e => e.Message.Contains("boat", StringComparison.OrdinalIgnoreCase)).TakeLast(3))
                {
                    _o.WriteLine($"ZZB log: {e.Message}");
                }

                return;
            }
        }

        _o.WriteLine($"ZZB gave up at {w.Clock}");
    }

    /// <summary>Why no sheep land: ZZ_SRC, the click, the barn's ask and room, then every boat's own line for ZZ_MAXYEARS.</summary>
    [Fact]
    public void Why()
    {
        if (Environment.GetEnvironmentVariable("ZZ_WHY") is not string src) { return; }
        var log = new Kith.Sim.Logging.InMemoryLogSink(Kith.Sim.Logging.LogLevel.Info);
        SaveOpened opened = SaveFile.Open(src, ShippedConfig.Load(), log);
        SimLoop loop = opened.Loop ?? throw new InvalidOperationException("refused");
        SimWorld w = loop.World;
        int picked = Click(w);
        _o.WriteLine($"ZZD sell: {Sell(w)}; tailor shops {w.Workplaces.Count(x => x.Kind == JobKind.Tailor && !x.IsSite)} known {w.IsUnlocked(BuildingKind.TailorShop)}");
        void Say(string when)
        {
            foreach (Workplace b in w.Workplaces.Where(x => x.Kind == JobKind.Herdsman))
            {
                _o.WriteLine($"ZZD {when} {b.Name} site {b.IsSite} closed {b.Closed} fence {b.FenceStands} kind {b.HerdKind} head {b.HerdHead} "
                    + $"pastureTiles {w.Zones.WorkGroundTiles(b.Id)} pastureFor {w.PastureFor(b)} "
                    + $"workers {b.WorkerIds.Count} bufferWool {b.Store[Goods.Wool]} bufferHay {b.Store[Goods.Hay]} states {string.Join(",", b.WorkerIds.Select(id => w.FindVillager(id)?.State.ToString() ?? "?"))}");
            }

            _o.WriteLine($"ZZD {when} sheepOrder {w.TradeBuyHeadOf(Sheep)} hills sheep {w.NeighbourStocks[0].HeadOf(Sheep)} lowlands {w.NeighbourStocks[1].HeadOf(Sheep)} ask {w.AskOfAnimals(0, Sheep)} "
                + $"wool {w.InStores(Goods.Wool)} ever {w.WoolEverHeld} learned {w.WoolCoatsLearned} woolCoats {w.InStores(Goods.WoolCoat)} "
                + $"post {(w.Workplaces.FirstOrDefault(x => x.Kind == JobKind.Merchant && !x.IsSite) is Workplace p && w.PostStoreOf(p) is StoreBuilding ps ? string.Join(",", Enumerable.Range(0, w.GoodsCatalog.Count).Where(g => ps.Store[(Goods)g] > 0).Select(g => $"{w.GoodsCatalog.NameOf((Goods)g)}:{ps.Store[(Goods)g]}")) : "none")} "
                + $"buyHead {w.TradeBuyHead} boats {w.BoatsEverCame} boat {(w.Boat is null ? "none" : $"n{w.Boat.NeighbourId} docks {w.Boat.DocksAtTick}")} tick {w.Tick}");
        }

        foreach (StoreBuilding st in w.StoreBuildings)
        {
            _o.WriteLine($"ZZD store {st.Name} kind {st.Kind} storage {st.IsStorage} accepts {st.CanEverHold(Goods.Wool)} allows {st.PlayerAllows(Goods.Wool)} "
                + $"room {st.HasRoomFor(Goods.Wool)} gives {st.Gives(Goods.Wool)} stocking {st.Stocking} leatherAllowed {st.PlayerAllows(Goods.Leather)} clothingRoom {st.HasRoomFor(Goods.Clothing)}");
        }

        _o.WriteLine($"ZZD somewhere {w.SomewhereToPut(Goods.Wool)} worthClearing {string.Join(",", w.Workplaces.Where(x => x.Kind == JobKind.Herdsman).Select(x => w.GoodWorthClearing(x)?.ToString() ?? "none"))}");
        Say($"load {w.Clock} picked {picked}");
        int cap = w.Config.TicksPerYear * Env("ZZ_MAXYEARS", 10);
        int seen = log.Entries.Count;
        for (int t = 0; t < cap; t++)
        {
            loop.StepOnce();
            for (; seen < log.Entries.Count; seen++)
            {
                string m = log.Entries[seen].Message;
                if (m.Contains("boat", StringComparison.OrdinalIgnoreCase) || m.Contains("sheep", StringComparison.OrdinalIgnoreCase)
                    || m.Contains("wool", StringComparison.OrdinalIgnoreCase) || m.Contains("flock", StringComparison.OrdinalIgnoreCase)
                    || m.Contains("trading post", StringComparison.OrdinalIgnoreCase))
                {
                    _o.WriteLine($"ZZL {w.Clock} {m}");
                }
            }

            if (t % (w.Config.TicksPerYear / 4) == 0) { Say(w.Clock.ToString()!); }
        }
    }

    public static IEnumerable<object[]> Saves()
    {
        string? root = Environment.GetEnvironmentVariable("ZZ_SAVES");
        if (root is null) { return new[] { new object[] { "none", "none" } }; }
        var dirs = Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal).ToList();
        var only = Environment.GetEnvironmentVariable("ZZ_ONLY")?.Split(',').ToHashSet();
        if (only is not null) { dirs = dirs.Where(d => only.Contains(Path.GetFileName(d))).ToList(); }
        var rows = new List<object[]>();
        foreach (string d in dirs)
        {
            string? f = Directory.GetFiles(d, "*.save").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (f is not null) { rows.Add(new object[] { Path.GetFileName(d), f }); }
        }

        return rows.Count == 0 ? new[] { new object[] { "none", "none" } } : rows;
    }
}

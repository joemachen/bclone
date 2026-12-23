using System.Globalization;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The region (D594, commit 4 of `specs/trade.md §11`; §4.2–4.3): three neighbours with their own stocks and needs,
/// asleep until the village has a trading post, stepped once a season after that; and barter rates derived from them.
/// </summary>
/// <remarks>
/// <para>
/// <b>Neighbours with reasons</b> (Joe, D587 call 7): a good a neighbour makes recovers an eighth of the way back to its
/// size each season — what it sold, it makes again; a good it wants is used up an eighth of its size each season — what it
/// bought, it eats (<c>region_seasons_to_recover</c>). So a rate moves because a stock moved, and the region panel can say why.
/// </para>
/// <para>
/// ⛔ <b>Once a season, never per tick</b> (CLAUDE.md), and <b>asleep until a post stands</b> (`trade.md §11.1`): a village
/// that never builds one mixes nothing for the region, and the goldens hold. The rates are derived and never hashed (D335).
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// The tick the region woke — the first season turn with a trading post standing; 0 while it sleeps (D594).
    /// </summary>
    public ulong RegionAwakeSince { get; internal set; }

    /// <summary>Whether a finished trading post stands — what wakes the region.</summary>
    public bool APostStands
    {
        get
        {
            for (int i = 0; i < Workplaces.Count; i++)
            {
                if (Workplaces[i] is { Kind: JobKind.Merchant, IsSite: false, Closed: false })
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The store a trading post keeps its goods in — the post's own building, on its own tile.</summary>
    public StoreBuilding? PostStoreOf(Workplace post)
    {
        ArgumentNullException.ThrowIfNull(post);
        return StoreAt(post.Tile) is { Kind: StoreKind.TradingPost } store ? store : null;
    }

    /// <summary>
    /// The first good at a post with no keep order on it — what a boat left, going home (id order, the determinism rule).
    /// Null when there is none. The merchant's errand and the quota's ask both read this one copy.
    /// </summary>
    public Goods? GoodToBringHome(StoreBuilding post)
    {
        ArgumentNullException.ThrowIfNull(post);
        for (int g = 0; g < post.Store.Slots; g++)
        {
            var goods = (Goods)g;
            if (post.Store[goods] > 0 && TradeKeep.For(goods) is null)
            {
                return goods;
            }
        }

        return null;
    }

    /// <summary>
    /// What goes down to sell: of the goods the post is short of with something to carry and room for it, <b>the one the
    /// post is furthest below its number of</b> (the first in id order among equals), so the post fills evenly — Joe's
    /// <i>"stock N at the post"</i> (`trade-economy.md §4`, D1361). Until D1361 it was the one the post held least of
    /// (D1078), and before D1078 the first such good in id order, when one big surplus of meat filled 797 of the post's
    /// 800 (the art lane's mock on a copy of <c>w10-sheep-by-boat</c>).
    /// </summary>
    public Goods? GoodToSell(StoreBuilding post)
    {
        ArgumentNullException.ThrowIfNull(post);
        Goods? furthest = null;
        int gap = 0;
        for (int g = 0; g < post.Store.Slots; g++)
        {
            var goods = (Goods)g;
            if (ToCarryDown(goods, post) > 0 && post.RoomFor(goods) > 0
                && TradeKeep.For(goods) is int n && n - post.Store[goods] is int below && (furthest is null || below > gap))
            {
                furthest = goods;
                gap = below;
            }
        }

        return furthest;
    }

    /// <summary>
    /// What the merchant may carry down of a good: what the post is short of its number, never more than the village can
    /// spare over its winter (<see cref="SpareForThePost"/>) — 0 with no order. ⛔ The most an armful may be.
    /// </summary>
    public int ToCarryDown(Goods goods, StoreBuilding post)
    {
        ArgumentNullException.ThrowIfNull(post);
        return TradeKeep.For(goods) is int n ? Math.Min(Math.Max(0, n - post.Store[goods]), SpareForThePost(goods)) : 0;
    }

    /// <summary>
    /// ⛔ <b>The winter guard</b> (`trade-economy.md §4`, D1361): what the village holds of a good that may go to the post.
    /// Firewood never below what its households keep against a winter (<see cref="FirewoodWantedFor"/>, every household's);
    /// a food never below the village's food floor (<see cref="FoodFloor"/>, across every food, as a pen's grain is —
    /// <see cref="GrainToSpare"/>); anything else all of it. What is at the post is not in <see cref="InStores"/>, and ⚠️ is
    /// taken out of <see cref="TotalFood"/>, which counts every store: food carried down is no longer the village's winter.
    /// </summary>
    public int SpareForThePost(Goods goods)
    {
        int held = InStores(goods);
        if (goods == Goods.Firewood)
        {
            return Math.Max(0, held - WinterFirewoodOfEveryHousehold());
        }

        if (GoodsCatalog[goods].Nutrition > 0)
        {
            return Math.Max(0, Math.Min(held, TotalFood() - FoodAtThePosts() - FoodFloor()));
        }

        return held;
    }

    /// <summary>The food at every trading post — counted by <see cref="TotalFood"/>, set aside for sale all the same.</summary>
    private int FoodAtThePosts()
    {
        int food = 0;
        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            if (StoreBuildings[i].Kind == StoreKind.TradingPost)
            {
                food += FoodIn(StoreBuildings[i].Store);
            }
        }

        return food;
    }

    /// <summary>What every household keeps at home against a winter, summed — the winter guard's firewood.</summary>
    private int WinterFirewoodOfEveryHousehold()
    {
        int wanted = 0;
        for (int i = 0; i < Households.Count; i++)
        {
            wanted += FirewoodWantedFor(Households[i]);
        }

        return wanted;
    }

    /// <summary>
    /// Why the post holds less of a good than its number, when the winter guard is what stopped the merchant — <i>"Holding 60
    /// at the post, not 200 — the village needs the rest of its firewood for the winter."</i> Null when it is not short, or
    /// is short only for want of the good. The post's window, on the good's row.
    /// </summary>
    public string? SayWhyThePostIsShort(Goods goods, StoreBuilding post)
    {
        ArgumentNullException.ThrowIfNull(post);
        if (TradeKeep.For(goods) is not int n || post.Store[goods] >= n)
        {
            return null;
        }

        int want = n - post.Store[goods], spare = SpareForThePost(goods);
        if (spare >= want || InStores(goods) <= spare)
        {
            return null;
        }

        string what = goods == Goods.Firewood ? "firewood" : "food";
        return $"Holding {post.Store[goods]:N0} at the post, not {n:N0} — the village needs the rest of its {what} for the winter.";
    }

    /// <summary>On a season's first tick: wake the region if a post now stands, or step its stocks if it is awake.</summary>
    internal void TendTheRegion()
    {
        if (Clock.DayOfSeason != 1 || Tick % (ulong)Config.TicksPerDay != 0UL || Config.Neighbours.Count == 0)
        {
            return;
        }

        if (RegionAwakeSince == 0)
        {
            if (APostStands)
            {
                RegionAwakeSince = Tick == 0 ? 1UL : Tick;
                SeedTheRegion();
                Boat = NextBoat(RegionAwakeSince, BoatsEverCame);
            }

            return;
        }

        StepTheRegion();
    }

    /// <summary>The region as it is the season it wakes: everything a neighbour makes at its size, everything it wants gone.</summary>
    private void SeedTheRegion()
    {
        for (int n = 0; n < Config.Neighbours.Count; n++)
        {
            NeighbourRow row = Config.Neighbours[n];
            NeighbourStock stock = NeighbourStocks[n];
            foreach (MaterialCost made in row.Makes)
            {
                stock.Held[(int)made.Goods] = made.Amount;
            }

            stock.Animals = row.MakesAnimals;
            for (int kind = 1; kind <= stock.Herds.Length; kind++)
            {
                stock.SetHeadOf(kind, row.HeadMadeOf(kind));
            }
        }
    }

    /// <summary>
    /// A season: what each neighbour makes comes back <c>region_seasons_to_recover</c>'s share of the way to its size;
    /// what it wants is used <c>region_wants_seasons_to_forget</c>'s share of its size (D1363). Held between nothing and double
    /// its size. ⭐ A want still over its size keeps the season it was last within it (<see cref="NeighbourStock.OverSince"/>):
    /// only this step lowers a want, so only this step can bring one back within.
    /// </summary>
    private void StepTheRegion()
    {
        int share = Config.RegionSeasonsToRecover;
        int forget = Config.RegionWantsSeasonsToForget;
        int season = SeasonCounted();
        for (int n = 0; n < Config.Neighbours.Count; n++)
        {
            NeighbourRow row = Config.Neighbours[n];
            NeighbourStock stock = NeighbourStocks[n];
            foreach (MaterialCost made in row.Makes)
            {
                stock.Held[(int)made.Goods] = Recover(stock.Held[(int)made.Goods], made.Amount, share);
            }

            foreach (MaterialCost wanted in row.Wants)
            {
                int g = (int)wanted.Goods;
                int held = stock.Held[g] - Math.Max(1, wanted.Amount / forget);
                stock.Held[g] = Math.Clamp(held, 0, wanted.Amount * 2);
                if (stock.Held[g] <= wanted.Amount)
                {
                    stock.OverSince[g] = 0;
                }
                else if (stock.OverSince[g] == 0)
                {
                    stock.OverSince[g] = Math.Max(1, season - 1); // a sale last season pushed it over
                }
            }

            stock.Animals = Recover(stock.Animals, row.MakesAnimals, share);
            for (int kind = 1; kind <= stock.Herds.Length; kind++)
            {
                if (row.HeadMadeOf(kind) is int size and > 0)
                {
                    stock.SetHeadOf(kind, Recover(stock.HeadOf(kind), size, share));
                }
            }
        }

        static int Recover(int held, int size, int share)
        {
            if (held >= size)
            {
                return Math.Min(held, size * 2);
            }

            return held + Math.Max(1, (size - held) / share);
        }
    }

    // ---------------------------------------------------------------
    //  Barter rates — derived, never hashed (D335)
    // ---------------------------------------------------------------

    /// <summary>
    /// What a neighbour asks, in worth a unit, for a good it makes: dearer as it runs short, cheaper as it piles up —
    /// <c>trade_worth</c> × between half and double (`trade.md §4.3`). Null for a good it does not make.
    /// </summary>
    public int? AskOf(int neighbour, Goods goods)
    {
        NeighbourRow row = Config.Neighbours[neighbour];
        foreach (MaterialCost made in row.Makes)
        {
            if (made.Goods == goods)
            {
                return Whole(Worth(goods) * Scarcity(NeighbourStocks[neighbour].Held[(int)goods], made.Amount) / 100);
            }
        }

        return null;
    }

    /// <summary>
    /// What a neighbour offers, in worth a unit, for a good it wants: up to double while it is short, as little as
    /// <c>trade_offer_floor_percent</c> once it is buried in it (`trade.md §4.3`; the floor its own since D1363). Null for a
    /// good it does not want.
    /// </summary>
    public int? OfferOf(int neighbour, Goods goods)
    {
        if (WantedSize(neighbour, goods) is not int size)
        {
            return null;
        }

        return Whole(Worth(goods) * Scarcity(NeighbourStocks[neighbour].Held[(int)goods], size, Config.TradeOfferFloorPercent) / 100);
    }

    /// <summary>
    /// ⭐ An offer in words, with its reason from the count and the town's size, never a stored string (`trade-economy.md §6.2`,
    /// D1363) — <i>"Willowdale still holds 1,800 of your firewood, from these four years: 2 each, not 4."</i> — and on a
    /// second line the sum: <i>"worth 4 × wants it 50% = 2"</i>, in Joe's scale (<see cref="SayWorth"/>, D1369; until then
    /// in the hundredths the sim keeps, <i>"200 each, not 400"</i>). Null for a good the town does not want.
    /// </summary>
    public string? SayTheOffer(int neighbour, Goods goods)
    {
        if (WantedSize(neighbour, goods) is not int size || OfferOf(neighbour, goods) is not int offer)
        {
            return null;
        }

        NeighbourStock stock = NeighbourStocks[neighbour];
        int held = stock.Held[(int)goods];
        int worth = Worth(goods);
        int percent = Scarcity(held, size, Config.TradeOfferFloorPercent);
        string town = NeighbourName(neighbour), name = GoodsCatalog.NameOf(goods);
        string said = held < size
            ? $"{town} is short of {name}: {SayWorth(offer)} each, not {SayWorth(worth)}."
            : held == size
                ? $"{town} has its fill of {name}: {SayWorth(offer)} each."
                : percent <= Config.TradeOfferFloorPercent
                    ? $"{town} is buried in your {name}: {SayWorth(offer)} each, the least it will give."
                    : $"{town} still holds {held:N0} of your {name}, from {Since(stock.OverSince[(int)goods])}: {SayWorth(offer)} each, not {SayWorth(worth)}.";
        bool rounded = worth * percent / 100 != offer;
        return $"{said}\nworth {SayWorth(worth)} × wants it {percent}% = {SayWorth(offer)}{(rounded ? ", to the nearest whole" : string.Empty)}";

        string Since(int over)
        {
            int seasons = over == 0 ? 0 : SeasonCounted() - over;
            return seasons switch
            {
                <= 0 => "this season",
                1 => "last season",
                < 4 => $"these {seasons} seasons",
                < 8 => "this past year",
                _ => $"these {seasons / 4} years",
            };
        }
    }

    /// <summary>The season of tick <see cref="Tick"/>, counted from one — the season of tick 0 is the first.</summary>
    private int SeasonCounted() => (int)(Tick / (ulong)Config.TicksPerSeason) + 1;

    /// <summary>The town's size for a good it wants, or null for one it does not.</summary>
    private int? WantedSize(int neighbour, Goods goods)
    {
        foreach (MaterialCost wanted in Config.Neighbours[neighbour].Wants)
        {
            if (wanted.Goods == goods)
            {
                return wanted.Amount;
            }
        }

        return null;
    }

    /// <summary>
    /// The rate for selling <paramref name="sell"/> to a neighbour for <paramref name="buy"/>: how many of one buys how
    /// many of the other, in the smallest whole numbers — or null when the neighbour does not want the one or make the
    /// other. ⭐ Always within 1:4 and 4:1 of the goods' worths (half to double on each side).
    /// </summary>
    public (int Give, int Get)? RateFor(int neighbour, Goods sell, Goods buy)
    {
        if (OfferOf(neighbour, sell) is not int offer || AskOf(neighbour, buy) is not int ask || offer <= 0 || ask <= 0)
        {
            return null;
        }

        int divisor = GreatestCommonDivisor(offer, ask);
        return (ask / divisor, offer / divisor);
    }

    /// <summary>
    /// A rate in the village's words, with its reason (`trade.md §4.3`): <i>"Ashford is short of firewood and has plenty
    /// of stone: 3 firewood buys 1 stone."</i> Null when the neighbour does not want the one or make the other.
    /// </summary>
    public string? SayTheRate(int neighbour, Goods sell, Goods buy)
    {
        if (RateFor(neighbour, sell, buy) is not (int give, int get))
        {
            return null;
        }

        NeighbourRow row = Config.Neighbours[neighbour];
        int[] held = NeighbourStocks[neighbour].Held;
        string wants = held[(int)sell] < SizeOf(row.Wants, sell) ? "is short of" : "has enough";
        string makes = held[(int)buy] >= SizeOf(row.Makes, buy) ? "has plenty of" : "is running low on";
        return $"{NeighbourName(neighbour)} {wants} {GoodsCatalog.NameOf(sell)} and {makes} {GoodsCatalog.NameOf(buy)}: "
            + $"{give} {GoodsCatalog.NameOf(sell)} buys {get} {GoodsCatalog.NameOf(buy)}.";

        static int SizeOf(IReadOnlyList<MaterialCost> rows, Goods goods)
        {
            foreach (MaterialCost row in rows)
            {
                if (row.Goods == goods)
                {
                    return row.Amount;
                }
            }

            return 0;
        }
    }

    /// <summary>
    /// A neighbour's name: the town names after the village's own, in turn — a pure function of the seed, never hashed,
    /// as the village's own name is not (<see cref="Name"/>).
    /// </summary>
    public string NeighbourName(int neighbour)
    {
        int count = Config.TownNames.Count;
        return Config.TownNames[(int)((Seed % (ulong)count + 1UL + (ulong)neighbour) % (ulong)count)];
    }

    /// <summary>
    /// ⭐ A price in whole numbers of Joe's scale (Joe, D1371: <i>"whole numbers only"</i>, then <i>"Prices whole in the game"</i>):
    /// a town's ask or offer, worked out in hundredths, is taken to the <b>nearest whole</b> (a half up) and <b>never below 1</b>
    /// — firewood 4, then 3, then 2, never 2.5 (`trade-economy.md §6.4`). Kept in hundredths still, so every sum stays an int.
    /// </summary>
    internal static int Whole(int hundredths) => Math.Max(100, (hundredths + 50) / 100 * 100);

    /// <summary>A good's base worth in barter — its row's <c>trade_worth</c>, in hundredths (see <see cref="SayWorth"/>).</summary>
    private int Worth(Goods goods) => GoodsCatalog[goods].TradeWorth * 100;

    /// <summary>
    /// ⭐ A worth as the player reads it, in Joe's scale (`trade-economy.md §6.4`, D1369). The sim keeps a unit's worth in
    /// hundredths of its <c>trade_worth</c>, so a town's want in percent stays a whole number (firewood 400, a cow 100,000 —
    /// D1076); said, it is divided back: <i>"4"</i>, <i>"1,000"</i>, with up to two places only where a want leaves a part
    /// (<i>"2.5"</i>, <i>"2.52"</i>). Exact, never rounded, so the numbers shown add up to what decides the trade.
    /// </summary>
    public static string SayWorth(long hundredths) => hundredths % 100 == 0
        ? (hundredths / 100).ToString("N0", CultureInfo.InvariantCulture)
        : (hundredths / 100m).ToString("#,0.##", CultureInfo.InvariantCulture);

    /// <summary>
    /// A floor to double: 200 % with none held, 100 % at its size, <paramref name="floor"/> % at (200 − floor) % of its size or
    /// more — half for what a town asks (at half again), <c>trade_offer_floor_percent</c> for what it offers (D1363).
    /// </summary>
    private static int Scarcity(int held, int size, int floor = 50)
    {
        if (size <= 0)
        {
            return 100;
        }

        return Math.Clamp(200 - (100 * held / size), floor, 200);
    }

    private static int GreatestCommonDivisor(int a, int b)
    {
        while (b != 0)
        {
            (a, b) = (b, a % b);
        }

        return a < 1 ? 1 : a;
    }
}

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
    /// what it wants is used that share of its size. Held between nothing and double its size.
    /// </summary>
    private void StepTheRegion()
    {
        int share = Config.RegionSeasonsToRecover;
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
                int held = stock.Held[(int)wanted.Goods] - Math.Max(1, wanted.Amount / share);
                stock.Held[(int)wanted.Goods] = Math.Clamp(held, 0, wanted.Amount * 2);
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
                return Worth(goods) * Scarcity(NeighbourStocks[neighbour].Held[(int)goods], made.Amount) / 100;
            }
        }

        return null;
    }

    /// <summary>
    /// What a neighbour offers, in worth a unit, for a good it wants: up to double while it is short, as little as half
    /// once it has plenty (`trade.md §4.3`). Null for a good it does not want.
    /// </summary>
    public int? OfferOf(int neighbour, Goods goods)
    {
        NeighbourRow row = Config.Neighbours[neighbour];
        foreach (MaterialCost wanted in row.Wants)
        {
            if (wanted.Goods == goods)
            {
                return Worth(goods) * Scarcity(NeighbourStocks[neighbour].Held[(int)goods], wanted.Amount) / 100;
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

    /// <summary>A good's base worth in barter — its row's <c>trade_worth</c>.</summary>
    private int Worth(Goods goods) => GoodsCatalog[goods].TradeWorth * 100;

    /// <summary>Half to double: 200 % with none held, 100 % at its size, 50 % at half again or more.</summary>
    private static int Scarcity(int held, int size)
    {
        if (size <= 0)
        {
            return 100;
        }

        return Math.Clamp(200 - (100 * held / size), 50, 200);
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

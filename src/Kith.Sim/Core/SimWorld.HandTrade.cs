using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>One good on one side of the hand trade: how many there are, and what each is worth today.</summary>
/// <param name="Goods">The good.</param>
/// <param name="Units">Aboard the boat, or at the post for sale.</param>
/// <param name="Worth">The neighbour's ask a unit (aboard) or its offer a unit (for sale), at the day's rates.</param>
/// <param name="Said">For a good for sale, its offer in words with the reason (<see cref="SimWorld.SayTheOffer"/>, D1363).</param>
public readonly record struct HandTradeRow(Goods Goods, int Units, int Worth, string Said = "");

/// <summary>One kind of beast aboard, on the boat's side of the hand trade (`trade-economy.md §5`, D1362).</summary>
/// <param name="Kind">The animal row.</param>
/// <param name="Head">Head left aboard.</param>
/// <param name="Worth">The neighbour's ask a head, at the day's rates.</param>
public readonly record struct HandTradeBeast(int Kind, int Head, int Worth);

/// <summary>
/// ⭐ Trading by hand with a tied-up boat (Joe, D1057: <c>specs/trade-window.md</c> Q1 A, <i>"q1: agree"</i>; built D1076,
/// §5). The standing orders still settle the day it docks; then, any day of its ten tied up, the Trade tab lists what is left
/// aboard and what is at the post for sale, and the player picks amounts on both sides. Paid in barter at the day's rates,
/// every unit conserved. Nothing new is saved: the post's store, what is left aboard and the neighbour's stock already are.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>
    /// What the Trade tab lists (§5.1): the goods left aboard that the neighbour asks a price for, and the goods at the post
    /// that the village sells (a number set on <i>Keep</i>, D1361: what the post holds) and the neighbour wants — each in id order, with its worth today. Null unless a
    /// boat is tied up at an open post. Beasts are <see cref="BeastsTheBoatTrades"/>' (D1362; until then only on the Beasts tab, D1051).
    /// </summary>
    public (IReadOnlyList<HandTradeRow> Aboard, IReadOnlyList<HandTradeRow> ForSale)? WhatTheBoatTrades()
    {
        if (!BoatIsDocked || Boat is not { GoodsLeftAboard: int[] aboard } boat || TheOpenPost() is not StoreBuilding post)
        {
            return null;
        }

        int n = boat.NeighbourId;
        var onBoat = new List<HandTradeRow>();
        var forSale = new List<HandTradeRow>();
        for (int g = 0; g < post.Store.Slots; g++)
        {
            var goods = (Goods)g;
            if (g < aboard.Length && aboard[g] > 0 && AskOf(n, goods) is int ask && ask > 0)
            {
                onBoat.Add(new HandTradeRow(goods, aboard[g], ask));
            }

            if (post.Store[goods] > 0 && TradeKeep.For(goods) is not null && OfferOf(n, goods) is int offer && offer > 0)
            {
                forSale.Add(new HandTradeRow(goods, post.Store[goods], offer, SayTheOffer(n, goods) ?? string.Empty));
            }
        }

        return (onBoat, forSale);
    }

    /// <summary>
    /// ⭐ The beasts on the boat's side of the Trade tab (Joe: <i>"i can click the amounts of goods they have that i want (e.g., 3
    /// cows)"</i>; `trade-economy.md §5`, D1362): each kind left aboard that its neighbour asks a price for, in row order, with
    /// its head and its worth a head today. Empty unless a boat is tied up at an open post.
    /// </summary>
    public IReadOnlyList<HandTradeBeast> BeastsTheBoatTrades()
    {
        var beasts = new List<HandTradeBeast>();
        if (!BoatIsDocked || Boat is not { HeadLeftAboard: int[] aboard } boat || TheOpenPost() is null)
        {
            return beasts;
        }

        for (int kind = 0; kind < aboard.Length; kind++)
        {
            if (aboard[kind] > 0 && AskOfAnimals(boat.NeighbourId, kind) is int ask && ask > 0)
            {
                beasts.Add(new HandTradeBeast(kind, aboard[kind], ask));
            }
        }

        return beasts;
    }

    /// <summary>
    /// <i>Trade</i> (§5.2): give <paramref name="give"/> from the post for <paramref name="take"/> from the boat — a player
    /// input. ⛔ Refused, saying why, unless a boat is tied up at an open post, something is taken, each good taken is aboard
    /// and priced, each good given is at the post, sold and wanted, the give fits the hold, <b>the give is worth at least the
    /// take</b> at the day's rates (read once, before anything moves), and the take fits at the post once the give has left.
    /// Otherwise everything moves at once, one log line says what, and worth given beyond the take is the boat's.
    /// ⭐ <paramref name="takeHead"/>, beasts by kind (D1362): each aboard and priced, counted with the goods' worth, and refused,
    /// in the holding pen's words, unless the barns of their kind and the pens have room for every head; they land as a
    /// bought beast lands (<see cref="LandTheBeasts"/>).
    /// </summary>
    public PlacementVerdict TradeByHand(IReadOnlyDictionary<Goods, int> give, IReadOnlyDictionary<Goods, int> take,
        IReadOnlyDictionary<int, int>? takeHead = null)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(give);
        ArgumentNullException.ThrowIfNull(take);
        takeHead ??= new Dictionary<int, int>();
        if (!BoatIsDocked || Boat is not { GoodsLeftAboard: int[] aboard } boat)
        {
            return PlacementVerdict.No("No boat is tied up at the post.");
        }

        if (TheOpenPost() is not StoreBuilding post)
        {
            return PlacementVerdict.No("No trading post is open to trade from.");
        }

        int n = boat.NeighbourId;
        string name = NeighbourName(n);
        int slots = post.Store.Slots;
        var given = new int[slots];
        var taken = new int[slots];
        if (Units(give, given) is string badGive)
        {
            return PlacementVerdict.No(badGive);
        }

        if (Units(take, taken) is string badTake)
        {
            return PlacementVerdict.No(badTake);
        }

        int[] heads = boat.HeadLeftAboard is int[] headAboard ? new int[headAboard.Length] : Array.Empty<int>();
        foreach ((int kind, int head) in takeHead)
        {
            if (head < 0)
            {
                return PlacementVerdict.No("A number of beasts cannot be less than none.");
            }

            if (kind < 0 || kind >= Config.Animals.Count)
            {
                return PlacementVerdict.No("No such beast is kept anywhere.");
            }

            if (head > 0 && kind >= heads.Length)
            {
                return PlacementVerdict.No($"The boat from {NeighbourName(boat.NeighbourId)} has no {Config.Animals[kind].Plural} aboard.");
            }

            if (kind < heads.Length)
            {
                heads[kind] = head;
            }
        }

        if (taken.Sum() == 0 && heads.Sum() == 0)
        {
            return PlacementVerdict.No("Pick something to take from the boat.");
        }

        // The day's rates, read once before anything moves (the docking's rule).
        long worthTaken = 0;
        long worthGiven = 0;
        for (int g = 0; g < slots; g++)
        {
            var goods = (Goods)g;
            string what = GoodsCatalog.NameOf(goods);
            if (taken[g] > 0)
            {
                int there = g < aboard.Length ? aboard[g] : 0;
                if (taken[g] > there)
                {
                    return PlacementVerdict.No($"The boat from {name} has {there} {what} aboard, not {taken[g]}.");
                }

                if (AskOf(n, goods) is not int ask || ask <= 0)
                {
                    return PlacementVerdict.No($"{name} asks nothing for {what}, so it does not sell it.");
                }

                worthTaken += (long)taken[g] * ask;
            }

            if (given[g] > 0)
            {
                if (TradeKeep.For(goods) is null)
                {
                    return PlacementVerdict.No($"The village does not sell {what} — set how much of it the post holds, and that is for sale.");
                }

                if (given[g] > post.Store[goods])
                {
                    return PlacementVerdict.No($"The post has {post.Store[goods]} {what}, not {given[g]}.");
                }

                if (OfferOf(n, goods) is not int offer || offer <= 0)
                {
                    return PlacementVerdict.No($"{name} does not want {what}.");
                }

                worthGiven += (long)given[g] * offer;
            }
        }

        int needPens = 0;
        for (int kind = 0; kind < heads.Length; kind++)
        {
            if (heads[kind] <= 0)
            {
                continue;
            }

            string plural = Config.Animals[kind].Plural;
            if (heads[kind] > boat.HeadLeftAboard![kind])
            {
                return PlacementVerdict.No($"The boat from {name} has {boat.HeadLeftAboard[kind]} {plural} aboard, not {heads[kind]}.");
            }

            if (AskOfAnimals(n, kind) is not int ask || ask <= 0)
            {
                return PlacementVerdict.No($"{name} asks nothing for {plural}, so it does not sell them.");
            }

            worthTaken += (long)heads[kind] * ask;
            needPens += Math.Max(0, heads[kind] - PastureHeadRoom(kind));
        }

        // ⛔ Room for every head picked, as the Beasts tab checks it: a barn of the kind first, then any pen (`holding-pen.md §5.6`).
        if (needPens > RoomInThePens())
        {
            int kindShort = Enumerable.Range(0, heads.Length).First(k => heads[k] > PastureHeadRoom(k));
            return PlacementVerdict.No($"No barn or pen has room for {heads[kindShort]} {Config.Animals[kindShort].Plural} — build a pen to hold them.");
        }

        if (given.Sum() > Config.TradeBoatHold)
        {
            return PlacementVerdict.No($"The boat's hold takes no more than {Config.TradeBoatHold} in one trade.");
        }

        if (worthGiven < worthTaken)
        {
            return PlacementVerdict.No($"What you give is worth {SayWorth(worthGiven)}; what you take is worth {SayWorth(worthTaken)}.");
        }

        if (!post.WouldHoldAll(given, taken))
        {
            return PlacementVerdict.No("The post has no room for all of that, even once what you give has gone.");
        }

        NeighbourStock stock = NeighbourStocks[n];
        for (int g = 0; g < slots; g++)
        {
            if (given[g] > 0)
            {
                if (!post.Store.TryTake((Goods)g, given[g]))
                {
                    throw new InvalidOperationException($"The hand trade checked {given[g]} {(Goods)g} at the post, and could not take it.");
                }

                stock.Held[g] += given[g];
            }
        }

        for (int g = 0; g < slots; g++)
        {
            if (taken[g] > 0)
            {
                var goods = (Goods)g;
                int landed = post.Put(goods, taken[g]);
                if (landed != taken[g])
                {
                    throw new InvalidOperationException($"The hand trade checked room for {taken[g]} {goods} at the post, and {landed} went in.");
                }

                stock.Held[g] -= landed;
                aboard[g] -= landed;
                if (goods == Goods.Wool)
                {
                    HeldWool(landed); // wool off a boat counts toward the wool coat, as off the docking
                }
            }
        }

        for (int kind = 0; kind < heads.Length; kind++)
        {
            if (heads[kind] > 0)
            {
                boat.HeadLeftAboard![kind] -= heads[kind];
                stock.SetHeadOf(kind, stock.HeadOf(kind) - heads[kind]);
                LandTheBeasts(kind, heads[kind]);
            }
        }

        string said = $"The village traded by hand with the boat from {name}: gave {Listed(given)} and took {Listed(taken, heads)}.";
        Narrate($"{said} {Clock.SeasonAndYear()}.");
        long over = worthGiven - worthTaken;
        return PlacementVerdict.Yes(over > 0 ? $"{said} The boat keeps {SayWorth(over)} worth more than it gave." : said);

        string? Units(IReadOnlyDictionary<Goods, int> side, int[] into)
        {
            foreach ((Goods goods, int units) in side)
            {
                if (units < 0)
                {
                    return "A number of goods cannot be less than none.";
                }

                if ((int)goods < 0 || (int)goods >= into.Length)
                {
                    return "No such good.";
                }

                into[(int)goods] = units;
            }

            return null;
        }
    }
}

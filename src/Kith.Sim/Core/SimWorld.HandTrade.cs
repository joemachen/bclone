using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>One good on one side of the hand trade: how many there are, and what each is worth today.</summary>
/// <param name="Goods">The good.</param>
/// <param name="Units">Aboard the boat, or at the post for sale.</param>
/// <param name="Worth">The neighbour's ask a unit (aboard) or its offer a unit (for sale), at the day's rates.</param>
public readonly record struct HandTradeRow(Goods Goods, int Units, int Worth);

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
    /// boat is tied up at an open post. Beasts are not here: they are bought on the Orders tab (D1051).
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
                forSale.Add(new HandTradeRow(goods, post.Store[goods], offer));
            }
        }

        return (onBoat, forSale);
    }

    /// <summary>
    /// <i>Trade</i> (§5.2): give <paramref name="give"/> from the post for <paramref name="take"/> from the boat — a player
    /// input. ⛔ Refused, saying why, unless a boat is tied up at an open post, something is taken, each good taken is aboard
    /// and priced, each good given is at the post, sold and wanted, the give fits the hold, <b>the give is worth at least the
    /// take</b> at the day's rates (read once, before anything moves), and the take fits at the post once the give has left.
    /// Otherwise everything moves at once, one log line says what, and worth given beyond the take is the boat's.
    /// </summary>
    public PlacementVerdict TradeByHand(IReadOnlyDictionary<Goods, int> give, IReadOnlyDictionary<Goods, int> take)
    {
        ArgumentNullException.ThrowIfNull(give);
        ArgumentNullException.ThrowIfNull(take);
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

        if (taken.Sum() == 0)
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

        if (given.Sum() > Config.TradeBoatHold)
        {
            return PlacementVerdict.No($"The boat's hold takes no more than {Config.TradeBoatHold} in one trade.");
        }

        if (worthGiven < worthTaken)
        {
            return PlacementVerdict.No($"What you give is worth {worthGiven}; what you take is worth {worthTaken}.");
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

        string said = $"The village traded by hand with the boat from {name}: gave {Listed(given)} and took {Listed(taken)}.";
        Narrate($"{said} {Clock.SeasonAndYear()}.");
        long over = worthGiven - worthTaken;
        return PlacementVerdict.Yes(over > 0 ? $"{said} The boat keeps {over} worth more than it gave." : said);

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

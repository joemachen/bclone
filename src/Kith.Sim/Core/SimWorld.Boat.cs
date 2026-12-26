using System.Text.Json.Nodes;
using Kith.Sim.Persistence;
using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ The boat (D595, commit 5 of `specs/trade.md §11`; §4.4–4.5): a clock by hash, three ticks, and a settling of the
/// standing orders the day it docks.
/// </summary>
/// <remarks>
/// <para>
/// <b>A clock by hash, never a draw</b> (the knock's shape, D344): the year (two or three after the last boat went), the
/// day (so the whole visit falls in spring to autumn) and the neighbour (either end of the river — the overland one has
/// no trader of its own, `caravan.md §5.7`) are <see cref="NameHash.BoatRoll"/> of the seed and the visit count. The same seed brings the
/// same boats, and no stream moves.
/// </para>
/// <para>
/// <b><see cref="Boat"/> is always the next boat once the region is awake</b> — scheduled when the region wakes, and again
/// the tick the last one has sailed off the map — so <i>when is the next boat due</i> is a read, not a second fact.
/// </para>
/// <para>
/// ⭐ <b>Settling is barter at the day's rate</b>: the post's goods for sale that the neighbour wants (up to the hold) are
/// the village's credit; the buy orders are met from the boat's cargo, good by good, as far as the credit pays; then the
/// boat takes, good by good, just enough to cover what it left — the last unit may overpay by less than its own worth.
/// Every unit is conserved: what left the post the neighbour gained, what came the neighbour lost. ⛔ Nothing is sold for
/// nothing — with no buy order the boat takes nothing — and ⛔ a good with a keep order is never left (it would sit at
/// the post for sale).
/// </para>
/// </remarks>
public sealed partial class SimWorld
{
    /// <summary>
    /// The post's standing order for animals, <i>buy up to M head</i> across the village's herds (D595, `trade.md §4.6`) —
    /// null with no order. Hashed sparsely, saved.
    /// </summary>
    public int? TradeBuyHead { get; internal set; }

    /// <summary>
    /// ⭐ The post's orders for the kinds after cattle (Joe, D1046: sheep are bought <b>by hand at the post</b>,
    /// `warm-clothing.md §11.1` 3), by animal id — index 0 unused, cattle's being <see cref="TradeBuyHead"/>, whose save key
    /// and hash stay as they were. Null for none. Saved as <c>trade_buy_head_&lt;id&gt;</c>, hashed only when set.
    /// </summary>
    private int?[] _buyHeadAfterCattle = Array.Empty<int?>();

    /// <summary>The post's order for <paramref name="kind"/>, <i>buy up to M head</i> — null with none (D1046).</summary>
    public int? TradeBuyHeadOf(int kind) =>
        kind == 0 ? TradeBuyHead : kind > 0 && kind < _buyHeadAfterCattle.Length ? _buyHeadAfterCattle[kind] : null;

    /// <summary>Puts an order in place, cattle's where it always was — set only through a player input or a load.</summary>
    private void PutTheOrder(int kind, int? head)
    {
        if (kind == 0)
        {
            TradeBuyHead = head;
            return;
        }

        if (_buyHeadAfterCattle.Length < Config.Animals.Count)
        {
            Array.Resize(ref _buyHeadAfterCattle, Config.Animals.Count);
        }

        _buyHeadAfterCattle[kind] = head;
    }

    /// <summary>The orders after cattle as <c>[kind, head]</c> pairs for the save — null with none, so a save reads as before D1046.</summary>
    private JsonArray? TheOrdersAfterCattle()
    {
        JsonArray? pairs = null;
        for (int kind = 1; kind < _buyHeadAfterCattle.Length; kind++)
        {
            if (_buyHeadAfterCattle[kind] is int head)
            {
                (pairs ??= new JsonArray()).Add(new JsonArray(kind, head));
            }
        }

        return pairs;
    }

    /// <summary>Reads the orders after cattle back (D1046) — none in a save from before; ⛔ a kind the run has not is refused.</summary>
    private void ReadTheOrdersAfterCattle(SaveReader save)
    {
        if (!save.HasValue("trade_buy_heads_after_cattle"))
        {
            return;
        }

        foreach ((int kind, int head) in save.Pairs("trade_buy_heads_after_cattle"))
        {
            if (kind <= 0 || kind >= Config.Animals.Count)
            {
                throw new SaveFormatException($"{save.Path}.trade_buy_heads_after_cattle: an order for animal {kind}, which this run does not have after cattle.");
            }

            PutTheOrder(kind, head);
        }
    }

    /// <summary>Ticks a boat sails on the map each way — in from its edge, and out past the post.</summary>
    public ulong BoatSailTicks => (ulong)(Config.TradeBoatSailDays * Config.TicksPerDay);

    /// <summary>Ticks a boat stays tied up at the post.</summary>
    public ulong BoatDockTicks => (ulong)(Config.TradeBoatDockDays * Config.TicksPerDay);

    /// <summary>
    /// Whether the boat is tied up at the post now — it has docked (and settled) and has not yet left. Read between ticks:
    /// the tick it docks has run, the tick it leaves has not.
    /// </summary>
    public bool BoatIsDocked => Boat is TradeBoat boat && Tick > boat.DocksAtTick && Tick <= boat.LeavesAtTick;

    /// <summary>
    /// The boat after <paramref name="after"/> — visit number <paramref name="visit"/> (`trade.md §4.4`): in the year two or
    /// three after <paramref name="after"/>'s, on a day that lets it sail in, tie up and sail out before winter, from one
    /// end of the river or the other. Null when no neighbour lies on the river. A pure function of the seed.
    /// </summary>
    public TradeBoat? NextBoat(ulong after, int visit)
    {
        int rivers = 0;
        for (int n = 0; n < Config.Neighbours.Count; n++)
        {
            rivers += Config.Neighbours[n].Direction == NeighbourDirection.Overland ? 0 : 1;
        }

        if (rivers == 0)
        {
            return null;
        }

        int pick = NameHash.BoatRoll(Seed, visit, 2, rivers - 1);
        int neighbour = 0;
        for (int n = 0; n < Config.Neighbours.Count; n++)
        {
            if (Config.Neighbours[n].Direction != NeighbourDirection.Overland && pick-- == 0)
            {
                neighbour = n;
                break;
            }
        }

        ulong ticksPerYear = (ulong)Config.TicksPerYear;
        ulong year = (after / ticksPerYear) + (ulong)Config.TradeBoatGapYearsFloor
            + (ulong)NameHash.BoatRoll(Seed, visit, 0, Config.TradeBoatGapYearsSpread);
        int lastDay = (3 * Config.DaysPerSeason) - (2 * Config.TradeBoatSailDays) - Config.TradeBoatDockDays - 1;
        ulong appears = (year * ticksPerYear) + (ulong)(NameHash.BoatRoll(Seed, visit, 1, lastDay) * Config.TicksPerDay);
        return new TradeBoat
        {
            NeighbourId = neighbour,
            AppearsAtTick = appears,
            DocksAtTick = appears + BoatSailTicks,
            LeavesAtTick = appears + BoatSailTicks + BoatDockTicks,
        };
    }

    /// <summary>
    /// Set the post's order for animals of <paramref name="kind"/> (a player input; cattle by default). ⛔ Refused while no
    /// barn of that kind has a pasture to put a beast on — and the refusal says so (`trade.md §4.6`; D1046 names the barn's
    /// card for a kind after cattle, which a barn must be picked for). Null clears it, always.
    /// </summary>
    public PlacementVerdict SetTradeBuyHead(int? head, int kind = 0)
    {
        ChangedOutsideTheTick();
        if (kind < 0 || kind >= Config.Animals.Count)
        {
            return PlacementVerdict.No("No such beast is kept anywhere.");
        }

        if (head is int wanted)
        {
            if (wanted < 0)
            {
                return PlacementVerdict.No("A number of beasts cannot be less than none.");
            }

            if (PastureHeadRoom(kind) + HeadKept(kind) + RoomInThePens() == 0) // ⭐ `holding-pen.md §5.6`: a pen takes any kind
            {
                return PlacementVerdict.No(WhyNoBarnTakes(kind).TrimEnd('.') + " — or build a pen to hold them.");
            }
        }

        PutTheOrder(kind, head);
        return head is not null && BuyFromTheTiedUpBoat(kind) is string said ? PlacementVerdict.Yes(said) : PlacementVerdict.Fine;
    }

    /// <summary>
    /// Why the post's order for <paramref name="kind"/> is refused — no barn with room for one. ⭐ D1335 (Joe's Stonebridge: <i>"i set
    /// my barn to pigs, it wouldnt let me accept them"</i>): a barn that keeps the kind is named, with what it lacks — the room (its
    /// pasture's wood, for pigs), or the mending of a barn fallen in. Only with no such barn at all is it <i>"No barn keeps…"</i>.
    /// </summary>
    private string WhyNoBarnTakes(int kind)
    {
        AnimalRow animal = Config.Animals[kind];
        string plural = animal.Plural;
        Workplace? fallen = null;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Herdsman, IsSite: false } barn && Keeps(barn, kind)
                && (kind != 0 || barn.HerdKind is not null || Zones.WorkGroundTiles(barn.Id) > 0))
            {
                if (!barn.Closed)
                {
                    return Zones.WorkGroundTiles(barn.Id) == 0
                        ? $"{Capitalised(barn.Name)} has no pasture — paint one round it, and a boat can bring {plural}."
                        : $"{Capitalised(barn.Name)}'s pasture has no room for {plural} — {WhyThereIsNoRoom(barn, animal, "it", ": ")}.";
                }

                fallen ??= barn;
            }
        }

        if (fallen is not null)
        {
            return $"{Capitalised(fallen.Name)} keeps {plural} but has fallen in — once the builders mend it, a boat can bring them.";
        }

        return kind == 0
            ? "There is nowhere to put a beast — paint a pasture round a barn first, and a boat can bring cattle."
            : $"No barn keeps {plural} — pick {plural} on a barn's card, with its pasture painted, and a boat can bring them.";
    }

    /// <summary>
    /// <i>Send the boat on</i> (Joe, D587 call 6): a docked boat leaves on the next tick. A player input like any other —
    /// its leaving tick moves, so it is in the hash. Refused with no boat at the post.
    /// </summary>
    public PlacementVerdict SendTheBoatOn()
    {
        ChangedOutsideTheTick();
        if (!BoatIsDocked || Boat is not TradeBoat boat)
        {
            return PlacementVerdict.No("No boat is tied up at the post.");
        }

        Boat = boat with { LeavesAtTick = Tick };
        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// ⭐ <i>Ask it to wait</i> (a player input, `trade-economy.md §7`, D1364; Joe: <i>"maybe the boat can be asked to wait a few
    /// days"</i>): a tied-up boat stays <c>trade_boat_wait_days</c> longer, <c>trade_boat_wait_most_days</c> at most a visit, and
    /// never so late it cannot sail off the map before winter — the rule <see cref="NextBoat"/> times every boat by. It costs
    /// nothing. Allowed with the sentence of when it now leaves, said in the log too; refused with why.
    /// </summary>
    public PlacementVerdict AskTheBoatToWait()
    {
        ChangedOutsideTheTick();
        if (!BoatIsDocked || Boat is not TradeBoat boat)
        {
            return PlacementVerdict.No("No boat is tied up at the post.");
        }

        int most = Config.TradeBoatWaitMostDays;
        if (boat.WaitedDays >= most)
        {
            return PlacementVerdict.No($"It has waited {most} days already — it leaves on the {SayTheDayOf(boat.LeavesAtTick)}.");
        }

        ulong latest = LatestABoatCanLeave(boat);
        if (boat.LeavesAtTick >= latest)
        {
            return PlacementVerdict.No($"It must be home before winter — it leaves on the {SayTheDayOf(boat.LeavesAtTick)}.");
        }

        ulong perDay = (ulong)Config.TicksPerDay;
        int days = Math.Min(Config.TradeBoatWaitDays, most - boat.WaitedDays);
        ulong leaves = Math.Min(boat.LeavesAtTick + ((ulong)days * perDay), latest);
        int waited = (int)((leaves - boat.LeavesAtTick + perDay - 1) / perDay);
        Boat = boat with { LeavesAtTick = leaves, WaitedDays = boat.WaitedDays + waited };
        string said = leaves == latest
            ? $"It must be home before winter — the boat from {NeighbourName(boat.NeighbourId)} will wait until the {SayTheDayOf(leaves)}, and no longer."
            : $"The boat from {NeighbourName(boat.NeighbourId)} will wait until the {SayTheDayOf(leaves)}.";
        Narrate(said);
        return PlacementVerdict.Yes(said);
    }

    /// <summary>
    /// The last tick a boat can cast off and still sail off the map before the winter of its year — the same bound
    /// <see cref="NextBoat"/> picks its day by.
    /// </summary>
    private ulong LatestABoatCanLeave(TradeBoat boat)
    {
        ulong ticksPerYear = (ulong)Config.TicksPerYear;
        ulong winter = (boat.DocksAtTick / ticksPerYear * ticksPerYear) + (3UL * (ulong)Config.TicksPerSeason);
        return winter - BoatSailTicks - 1;
    }

    /// <summary>A tick's day in words: <i>"24th of summer"</i>.</summary>
    public string SayTheDayOf(ulong tick)
    {
        SimClock day = SimClock.FromTick(tick, Config);
        int n = day.DayOfSeason;
        string ending = (n % 100) is >= 11 and <= 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return $"{n}{ending} of {SeasonRules.Named(day.Season).ToLowerInvariant()}";
    }

    /// <summary>When the next boat is due, as far as the post knows — the post's window (`trade.md §4.5`).</summary>
    public string SayWhenTheBoatIsDue()
    {
        if (Boat is not TradeBoat boat)
        {
            return "No boat will come until a trading post stands.";
        }

        string name = NeighbourName(boat.NeighbourId);
        if (BoatIsDocked)
        {
            ulong days = (boat.LeavesAtTick - Tick + (ulong)Config.TicksPerDay - 1) / (ulong)Config.TicksPerDay;
            return $"The boat from {name} is tied up at the post for {days} more day{(days == 1 ? string.Empty : "s")}.";
        }

        if (Tick >= boat.AppearsAtTick && Tick <= boat.DocksAtTick)
        {
            return $"A boat from {name} is on the river, coming to the post.";
        }

        if (Tick > boat.LeavesAtTick)
        {
            return $"The boat from {name} has sailed on.";
        }

        ulong ticksPerYear = (ulong)Config.TicksPerYear;
        ulong yearsAhead = (boat.AppearsAtTick / ticksPerYear) - (Tick / ticksPerYear);
        return yearsAhead switch
        {
            0 => "A boat is expected before the winter.",
            1 => "No boat is expected before next spring.",
            2 => "No boat is expected before the spring after next.",
            _ => $"No boat is expected for {yearsAhead} years.",
        };
    }

    /// <summary>
    /// What a boat carries, derived (`trade.md §4.3`, Joe's <i>"random assortment"</i>): a share of everything its
    /// neighbour makes, 25–75 % of what it holds, picked by hash of the seed, the visit and the good — and its beasts the
    /// same way. Never hashed: it is a function of the neighbour's stock and the visit count.
    /// </summary>
    /// <remarks>
    /// ⛔ <b>The cattle's salt is frozen at 20</b> — the count of goods when beasts first sailed (D595): it was the goods'
    /// count, and a good added since (W10's wool) would have changed every cattle cargo and moved the goldens. A kind after
    /// cattle salts at 1000 + its id, clear of any good's.
    /// </remarks>
    public (int[] Goods, int[] Head) CargoOf(TradeBoat boat)
    {
        ArgumentNullException.ThrowIfNull(boat);
        if (Tick <= boat.DocksAtTick)
        {
            return RollTheCargo(boat, BoatsEverCame);
        }

        // ⭐ Tied up (D1054): what is left aboard, as the boat remembers it — the roll's visit was counted at docking, so
        // re-rolling here names the next boat's cargo. A boat from a save before D1054 (or D1051) rolls its own visit again.
        (int[] goods, int[] head) = boat.GoodsLeftAboard is null || boat.HeadLeftAboard is null
            ? RollTheCargo(boat, Math.Max(0, BoatsEverCame - 1))
            : (Array.Empty<int>(), Array.Empty<int>());
        return ((int[]?)boat.GoodsLeftAboard?.Clone() ?? goods, (int[]?)boat.HeadLeftAboard?.Clone() ?? head);
    }

    /// <summary>A visit's cargo by the seed (D595, D1046): a share of what its neighbour holds, a good and a kind at a time.</summary>
    private (int[] Goods, int[] Head) RollTheCargo(TradeBoat boat, int visit)
    {
        NeighbourRow row = Config.Neighbours[boat.NeighbourId];
        NeighbourStock stock = NeighbourStocks[boat.NeighbourId];
        var goods = new int[stock.Held.Length];
        foreach (MaterialCost made in row.Makes)
        {
            int g = (int)made.Goods;
            goods[g] = stock.Held[g] * NameHash.CargoShare(Seed, visit, g, 25, 75) / 100;
        }

        var head = new int[Config.Animals.Count];
        for (int kind = 0; kind < head.Length; kind++)
        {
            // ⭐ A kind rides only on the boats its chance gives it (Joe, D1046) — rolled per visit and kind; 100 skips the
            // roll, so cattle's cargo is untouched. Attempt 3 + kind keeps clear of the boat's own rolls (0–2).
            int chance = Config.Animals[kind].BoatChancePercent;
            if (chance < 100 && NameHash.BoatRoll(Seed, visit, 3 + kind, 99) >= chance)
            {
                continue;
            }

            head[kind] = stock.HeadOf(kind) * NameHash.CargoShare(Seed, visit, kind == 0 ? CattleCargoSalt : 1000 + kind, 25, 75) / 100;
        }

        return (goods, head);
    }

    /// <summary>
    /// <i>", with sheep aboard"</i> — the beasts a boat carries only now and then (an animal row's chance under 100, D1046), for
    /// its arrival line, so the player hears of sheep in time to set the post's order; empty when it carries none.
    /// </summary>
    public string AboardByChance(TradeBoat boat)
    {
        int[] head = CargoOf(boat).Head;
        var kinds = new List<string>();
        for (int kind = 0; kind < head.Length; kind++)
        {
            if (head[kind] > 0 && Config.Animals[kind].BoatChancePercent < 100)
            {
                kinds.Add(Config.Animals[kind].Plural);
            }
        }

        return kinds.Count == 0 ? string.Empty : $", with {string.Join(" and ", kinds)} aboard";
    }

    /// <summary>The cattle cargo's salt: the goods' count when beasts first sailed, frozen (see <see cref="CargoOf"/>).</summary>
    private const int CattleCargoSalt = 20;

    /// <summary>
    /// What a neighbour asks, in worth, for one beast of <paramref name="kind"/> — its row's <c>trade_worth</c> × its scarcity,
    /// as a good's. Null where it keeps none of that kind.
    /// </summary>
    public int? AskOfAnimals(int neighbour, int kind = 0)
    {
        NeighbourRow row = Config.Neighbours[neighbour];
        int size = row.HeadMadeOf(kind);
        if (size <= 0 || kind < 0 || kind >= Config.Animals.Count)
        {
            return null;
        }

        return Whole(Config.Animals[kind].TradeWorth * Scarcity(NeighbourStocks[neighbour].HeadOf(kind), size)); // whole, D1371
    }

    /// <summary>Each tick: the boat comes into view, docks and settles, leaves, and once it is off the map the next is set.</summary>
    internal void SailTheBoat()
    {
        if (Boat is not TradeBoat boat)
        {
            return;
        }

        string name = NeighbourName(boat.NeighbourId);
        bool fromUpriver = Config.Neighbours[boat.NeighbourId].Direction == NeighbourDirection.Upriver;
        // ⭐ The passing banner (Joe, D587 call 6): a moment the village does not stop for, and its log line (D596).
        if (Tick == boat.AppearsAtTick)
        {
            RaiseMoment(
                $"A boat from {name}",
                $"A boat from {name} is coming {(fromUpriver ? "down" : "up")} the river to the trading post{AboardByChance(boat)}. {Clock.SeasonAndYear()}.",
                stops: false,
                Logging.LogCategory.Ordinary);
        }

        if (Tick == boat.DocksAtTick)
        {
            // Settled before it is counted, so the cargo is the one the post's window showed while it sailed in.
            if (SettleTheOrders(boat, name) is { } aboard)
            {
                Boat = boat with { GoodsLeftAboard = aboard.Goods, HeadLeftAboard = aboard.Head };
            }

            BoatsEverCame++;
        }

        if (Tick == boat.LeavesAtTick)
        {
            Narrate($"The boat from {name} is leaving, on {(fromUpriver ? "down" : "up")} the river.");
        }

        if (Tick >= boat.LeavesAtTick + BoatSailTicks)
        {
            Boat = NextBoat(boat.LeavesAtTick + BoatSailTicks, BoatsEverCame);
        }
    }

    /// <summary>The day it docks: the orders settled at the day's rate, every unit conserved, and said in one line.</summary>
    /// <returns>
    /// The goods (D1054) and beasts (D1051) left aboard — null where no post stands, so nothing more is sold.
    /// </returns>
    private (int[] Goods, int[] Head)? SettleTheOrders(TradeBoat boat, string name)
    {
        if (TheOpenPost() is not StoreBuilding post)
        {
            Narrate($"The boat from {name} tied up where no trading post stands, and will sail on.");
            return null;
        }

        int n = boat.NeighbourId;
        int slots = post.Store.Slots;
        (int[] cargo, int[] cargoHead) = CargoOf(boat);

        // The day's rates, read once before anything moves.
        (int[] offer, int[] forSale, long credit) = WhatPays(post, n);

        // What the orders ask for, from the cargo, as far as the credit pays — never a good the village sells.
        var left = new int[slots];
        int room = Config.TradeBoatHold;
        int free = post.Store.FreeSpace; // one count for every good — what the boat leaves shares the post's room
        long cost = 0;
        for (int g = 0; g < slots; g++)
        {
            var goods = (Goods)g;
            if (TradeBuy.For(goods) is int upTo && TradeKeep.For(goods) is null && AskOf(n, goods) is int ask && ask > 0)
            {
                int wanted = upTo - InStores(goods) - post.Store[goods];
                int units = Math.Min(Math.Min(wanted, cargo[g]), Math.Min(room, free));
                units = (int)Math.Min(units, (credit - cost) / ask);
                if (units > 0)
                {
                    left[g] = units;
                    room -= units;
                    free -= units;
                    cost += (long)units * ask;
                }
            }
        }

        // ⭐ Beasts, kind by kind, by the post's order for each (D595; Joe, D1046: bought by hand at the post) — a cap across
        // the herds of that kind, up to their pastures' room, as far as what is left of the credit pays, and never a beast the
        // boat does not carry. No order, no beast.
        var beasts = new int[cargoHead.Length];
        for (int kind = 0; kind < beasts.Length; kind++)
        {
            if (TradeBuyHeadOf(kind) is not int order || AskOfAnimals(n, kind) is not int beastAsk || beastAsk <= 0)
            {
                continue;
            }

            int wanted = Math.Min(order - HeadKept(kind), BeastRoom(kind));
            int bought = Math.Min(wanted, cargoHead[kind]);
            bought = (int)Math.Min(bought, (credit - cost) / beastAsk);
            beasts[kind] = Math.Max(0, bought);
            cost += (long)beasts[kind] * beastAsk;
        }

        if (cost == 0)
        {
            // ⭐ The post's order is named when the boat carried its kind and the post could not pay (W10, D1044; D1046 moved the
            // ask from the barns to the post): the line said "nobody had asked for anything it carried" while Joe's barn had asked
            // for 38 sheep — the ask was there, the pay not.
            string? asked = null;
            for (int kind = 0; kind < cargoHead.Length && asked is null; kind++)
            {
                if (cargoHead[kind] > 0 && TradeBuyHeadOf(kind) is int order && Math.Min(order - HeadKept(kind), BeastRoom(kind)) > 0
                    && AskOfAnimals(n, kind) is > 0)
                {
                    asked = Config.Animals[kind].Plural;
                }
            }

            string why = asked is not null
                ? (credit == 0
                    ? $"the post's order asked for {asked}, but the post held nothing {name} wants, and a boat is paid only from what is left there to sell"
                    : $"the post's order asked for {asked}, but what was left at the post to sell would not pay for one")
                : credit == 0
                ? $"the post held nothing {name} wants"
                : "nobody had asked for anything it carried";
            Narrate($"The boat from {name} called and found nothing to trade — {why}. {Clock.SeasonAndYear()}.");
            return (cargo, cargoHead);
        }

        // The boat takes just enough to cover what it left, good by good; what is not needed stays at the post.
        var took = new int[slots];
        long owed = cost;
        for (int g = 0; g < slots && owed > 0; g++)
        {
            if (forSale[g] > 0)
            {
                int units = (int)Math.Min(forSale[g], (owed + offer[g] - 1) / offer[g]);
                took[g] = units;
                owed -= (long)units * offer[g];
            }
        }

        NeighbourStock stock = NeighbourStocks[n];
        var goodsAboard = (int[])cargo.Clone();
        for (int g = 0; g < slots; g++)
        {
            var goods = (Goods)g;
            if (took[g] > 0 && post.Store.TryTake(goods, took[g]))
            {
                stock.Held[g] += took[g];
            }

            if (left[g] > 0)
            {
                int landed = post.Put(goods, left[g]);
                stock.Held[g] -= landed;
                goodsAboard[g] = Math.Max(0, goodsAboard[g] - landed);
                if (goods == Goods.Wool)
                {
                    HeldWool(landed); // W10: wool off a boat counts toward the wool coat as a fleece shorn does
                }
            }
        }

        for (int kind = 0; kind < beasts.Length; kind++)
        {
            stock.SetHeadOf(kind, stock.HeadOf(kind) - beasts[kind]);
            LandTheBeasts(kind, beasts[kind]);
        }

        Narrate($"The boat from {name} took {Listed(took)} and left {Listed(left, beasts)}. {Clock.SeasonAndYear()}.");
        var aboard = new int[cargoHead.Length];
        for (int kind = 0; kind < aboard.Length; kind++)
        {
            aboard[kind] = Math.Max(0, cargoHead[kind] - beasts[kind]);
        }

        return (goodsAboard, aboard);
    }

    /// <summary>The first standing, open trading post's store — where the boat trades — or null.</summary>
    internal StoreBuilding? TheOpenPost()
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Merchant, IsSite: false, Closed: false } standing && PostStoreOf(standing) is StoreBuilding post)
            {
                return post;
            }
        }

        return null;
    }

    /// <summary>
    /// What pays a boat from <paramref name="n"/> today (D595): each good for sale at the post that it wants, at its offer, up to
    /// the hold — the offers, the units, and the credit they make. Read before anything moves.
    /// </summary>
    private (int[] Offer, int[] ForSale, long Credit) WhatPays(StoreBuilding post, int n)
    {
        int slots = post.Store.Slots;
        var offer = new int[slots];
        var forSale = new int[slots];
        int hold = Config.TradeBoatHold;
        long credit = 0;
        for (int g = 0; g < slots; g++)
        {
            var goods = (Goods)g;
            if (TradeKeep.For(goods) is not null && post.Store[goods] > 0 && OfferOf(n, goods) is int o && o > 0)
            {
                offer[g] = o;
                forSale[g] = Math.Min(post.Store[goods], hold);
                hold -= forSale[g];
                credit += (long)forSale[g] * o;
            }
        }

        return (offer, forSale, credit);
    }

    /// <summary>
    /// ⭐ An order set while the boat is tied up buys from it at once (Joe, D1051: <i>"Any day it's tied up"</i>): beasts of
    /// <paramref name="kind"/> up to the order less the head kept, the pastures' room and what is left aboard, as far as what is
    /// for sale at the post pays — the docking sale's own rule. Returns what was said, or null when the boat is not tied up or
    /// carries none of the kind (the order then waits for the next boat, as every order does).
    /// </summary>
    private string? BuyFromTheTiedUpBoat(int kind)
    {
        if (!BoatIsDocked || Boat is not { HeadLeftAboard: int[] aboard } boat || kind >= aboard.Length || aboard[kind] <= 0
            || TradeBuyHeadOf(kind) is not int order || TheOpenPost() is not StoreBuilding post)
        {
            return null;
        }

        int n = boat.NeighbourId;
        string name = NeighbourName(n);
        string plural = Config.Animals[kind].Plural;
        if (AskOfAnimals(n, kind) is not int ask || ask <= 0)
        {
            return null;
        }

        int wanted = Math.Min(order - HeadKept(kind), BeastRoom(kind));
        if (wanted <= 0)
        {
            return null;
        }

        (int[] offer, int[] forSale, long credit) = WhatPays(post, n);
        int bought = (int)Math.Min(Math.Min(wanted, aboard[kind]), credit / ask);
        if (bought <= 0)
        {
            string why = credit == 0
                ? $"the post holds nothing {name} wants, and a boat is paid only from what is left there to sell"
                : "what is left at the post to sell would not pay for one";
            string none = $"The boat from {name} is tied up with {aboard[kind]} {plural} aboard, but {why}.";
            Narrate($"{none} {Clock.SeasonAndYear()}.");
            return none;
        }

        // The boat takes just enough to cover them, good by good, as at its docking.
        long owed = (long)bought * ask;
        var took = new int[offer.Length];
        NeighbourStock stock = NeighbourStocks[n];
        for (int g = 0; g < offer.Length && owed > 0; g++)
        {
            if (forSale[g] > 0)
            {
                int units = (int)Math.Min(forSale[g], (owed + offer[g] - 1) / offer[g]);
                if (post.Store.TryTake((Goods)g, units))
                {
                    took[g] = units;
                    stock.Held[g] += units;
                    owed -= (long)units * offer[g];
                }
            }
        }

        var beasts = new int[aboard.Length];
        beasts[kind] = bought;
        aboard[kind] -= bought;
        stock.SetHeadOf(kind, stock.HeadOf(kind) - bought);
        LandTheBeasts(kind, bought);
        string said = $"The boat from {name}, tied up at the post, took {Listed(took)} and left {Listed(new int[offer.Length], beasts)}.";
        Narrate($"{said} {Clock.SeasonAndYear()}.");
        return said;
    }

    /// <summary>
    /// Bought beasts of <paramref name="kind"/> through the one door (`holding-pen.md` W2): the barns of their kind with room in id order,
    /// then the holding pens nearest the post — never past what a pasture or a pen holds.
    /// </summary>
    internal void LandTheBeasts(int kind, int beasts)
    {
        GridPos from = TheOpenPost() is StoreBuilding post ? post.Tile : FirstHomeOrFoundingSite();
        _ = HouseTheBeasts(kind, beasts, from, TheOpenPost() is not null ? "the trading post" : "the boat", new List<(string Name, int Head)>());
    }

    /// <summary>Whether a barn keeps <paramref name="kind"/> — a barn never picked keeps cattle, as every herd before W10.</summary>
    private static bool Keeps(Workplace barn, int kind) => (barn.HerdKind ?? 0) == kind;

    /// <summary>
    /// Head of <paramref name="kind"/> the village holds: its standing herds, ⭐ its pens, and the droves walking to a barn or pen
    /// (`holding-pen.md §5.6`, §5.8, D1345) — so an order is a cap on them all, and a boat never buys again what is on the road.
    /// </summary>
    public int HeadKept(int kind)
    {
        int head = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Herdsman, IsSite: false } barn && Keeps(barn, kind))
            {
                head += barn.HerdHead;
            }
        }

        for (int i = 0; i < Pens.Count; i++)
        {
            head += Pens[i].HeadOf(kind);
        }

        for (int i = 0; i < Droves.Count; i++)
        {
            if (Droves[i].Animal == kind && Droves[i].Goal != DroveGoal.Edge)
            {
                head += Droves[i].Head;
            }
        }

        return head;
    }

    /// <summary>Head of <paramref name="kind"/> the village has room for: its barns' pastures and ⭐ every pen (`holding-pen.md §5.6`).</summary>
    private int BeastRoom(int kind) => PastureHeadRoom(kind) + RoomInThePens();

    /// <summary>Head of <paramref name="kind"/> the village's open barns' pastures could still take.</summary>
    private int PastureHeadRoom(int kind)
    {
        int room = 0;
        for (int i = 0; i < Workplaces.Count; i++)
        {
            if (Workplaces[i] is { Kind: JobKind.Herdsman, IsSite: false, Closed: false } barn && Keeps(barn, kind))
            {
                room += Math.Max(0, PastureFor(barn) - barn.HerdHead - WalkingTo(DroveGoal.Barn, barn.Id)); // §5.8: spoken for
            }
        }

        return room;
    }

    /// <summary>"60 firewood, 20 stone and 3 sheep" — goods in id order, then beasts kind by kind, in words.</summary>
    private string Listed(int[] units, int[]? beasts = null)
    {
        var parts = new List<string>();
        for (int g = 0; g < units.Length; g++)
        {
            if (units[g] > 0)
            {
                parts.Add($"{units[g]} {GoodsCatalog.NameOf((Goods)g)}");
            }
        }

        for (int kind = 0; beasts is not null && kind < beasts.Length && kind < Config.Animals.Count; kind++)
        {
            if (beasts[kind] > 0)
            {
                AnimalRow animal = Config.Animals[kind];
                parts.Add($"{beasts[kind]} {(beasts[kind] == 1 ? animal.Name : animal.Plural)}");
            }
        }

        return parts.Count switch
        {
            0 => "nothing",
            1 => parts[0],
            _ => string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[^1],
        };
    }
}

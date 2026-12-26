using Kith.Sim.World;

namespace Kith.Sim.Core;

/// <summary>
/// ⭐ What the barn's card and the post's window say (D596, commit 6 of `specs/trade.md §11`) — the sim's own words, so
/// the view never restates a rule (D142: a preview computed from a second copy of the condition is a preview that can
/// lie). And the post's orders as player inputs, with their refusals.
/// </summary>
public sealed partial class SimWorld
{
    /// <summary>Days of winter feeding the barn's hay covers for the herd it holds now; null with no herd.</summary>
    public int? HayDaysFor(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        int perDay = barn.HerdHead * (AnimalOf(barn)?.HayPerHeadPerWinterDay ?? 0);
        return perDay == 0 ? null : HayHeldFor(barn) / perDay;
    }

    /// <summary>
    /// The barn's card status, in one sentence with its reason (`trade.md §11` row 6: <i>N head, hay for N days, why</i>).
    /// </summary>
    public string SayTheHerd(Workplace barn)
    {
        ArgumentNullException.ThrowIfNull(barn);
        string plural = AnimalOf(barn)?.Plural ?? "beasts";
        int tiles = Zones.WorkGroundTiles(barn.Id);
        int room = PastureFor(barn);
        if (tiles == 0)
        {
            return $"No pasture — give the barn ground round it, and {plural} can graze there.";
        }

        if (barn.HerdHead == 0)
        {
            return SayTheEmptyBarn(barn, plural, tiles, room);
        }

        int days = HayDaysFor(barn) ?? 0;
        string head = $"{barn.HerdHead} head";

        // ⭐ A full barn makes the cull wait (D1184, `food-reaches-the-table.md §3.4`) — said first, because it is the one thing here
        // the player is asked to answer: carrying, a granary nearer, or more hands.
        if (CullIsOwed(barn) && !RoomForTheCull(barn))
        {
            return $"{head} — the cull waits: {barn.Name} is full, {FoodIn(barn.Store).Grouped()} food waiting to be carried to a granary.";
        }
        if (Clock.IsWinter)
        {
            // ⭐ 7F (D1249): a slaughter not finished in autumn goes on — said first, since the hay is laid in for the stock alone.
            if (SlaughterIsOwed(barn))
            {
                return $"{head} in for the winter — still being killed down to the {WinterStock(barn)} kept; the hay is laid in for them.";
            }

            int left = Config.DaysPerSeason - Clock.DayOfSeason + 1;
            return days >= left
                ? $"{head} in for the winter — hay for {days} days, and {left} of winter left."
                : $"{head} in for the winter — hay for only {days} days with {left} left; a beast is lost each day it runs short.";
        }

        // ⭐ 7F (D1249): a kind killed before winter has its hay laid in for the stock kept, so its days are counted for the stock —
        // counted for today's head, Hollowmere's pig card said "hay for 14 winter days of 30" beside "the winter's hay is in".
        string hay = $"hay for {days} winter days of {Config.DaysPerSeason}";
        if (AnimalOf(barn) is { SlaughteredInAutumn: true } kept && WinterStock(barn) is int keptHead and > 0)
        {
            int keptDays = HayHeldFor(barn) / (keptHead * Math.Max(1, kept.HayPerHeadPerWinterDay));
            hay = $"hay for {keptDays} winter days of {Config.DaysPerSeason} for the {keptHead} kept";
        }

        string grazing = AnimalOf(barn) is { Grazes: Grazing.Wood } pigs
            ? $"{head} in the woods of {tiles} tiles ({WoodedPastureOf(barn)} wooded: room for {room} — {pigs.Plural} feed in the woods, "
              + $"open ground holds none) — {hay}"
            : $"{head} grazing {tiles} tiles (room for {room}) — {hay}";

        // ⭐ 7F (`farmyard.md §4`): the autumn's slaughter — owed, then done — and the hens' laying, said before the hay.
        if (AnimalOf(barn) is { SlaughteredInAutumn: true } killed && Clock.Season == Season.Fall)
        {
            int stock = WinterStock(barn);
            if (SlaughterIsOwed(barn))
            {
                return barn.WorkerIds.Count == 0
                    ? grazing + $"; nobody is seated to kill them for the winter — all {barn.HerdHead} will eat hay through it, "
                      + $"and the hay is laid in for {stock}."
                    : grazing + $"; the herder is killing them for the winter — {stock} to keep.";
            }

            grazing += $"; killed for the winter — {stock} kept for the spring";
        }

        if (AnimalOf(barn) is { Lays: Goods laid } layers && Clock.Season is Season.Spring or Season.Summer)
        {
            // ⭐ A milk (7G, `kitchen.md §5.1`): "milking", and only while a creamery stands to take it — said once the creamery is
            // known; before that a cattle barn's card reads as it always did. The hens' words are 7F's, unchanged.
            bool gathered = string.IsNullOrEmpty(layers.LaidWork);
            BuildingKind? takenAt = gathered ? null : WhereTheMilkGoes(laid);
            if (!gathered && !SomebodyTakesTheLaid(laid))
            {
                grazing += takenAt is BuildingKind hut && WhyNotYet(hut) is null
                    ? $"; nobody milks them — no {BuildingsCatalog.NameOf(hut)} stands to take the {GoodsCatalog.NameOf(laid)}"
                    : string.Empty;
            }
            else
            {
                grazing += barn.WorkerIds.Count == 0
                    ? (gathered ? $"; nobody gathers the {GoodsCatalog.NameOf(laid)}" : $"; nobody is {layers.LaidWork}") + $" — a barn of {layers.Plural} needs a herder"
                    : gathered ? $"; the herder is gathering the {GoodsCatalog.NameOf(laid)}" : $"; the herder is {layers.LaidWork}";
            }
        }

        // ⭐ The shearing (W10, §5.3): owed, then the summer's fleeces said; a summer gone unshorn said until the year turns.
        if (ShearIsOwed(barn))
        {
            if (!RoomForAFleece(barn))
            {
                return grazing + $"; the shearing waits — {barn.Name} is full and wants carrying to a store.";
            }

            return barn.WorkerIds.Count == 0
                ? grazing + $"; {barn.ShornThisYear} of {barn.HerdHead} shorn — nobody is shearing the flock; a barn needs a herder."
                : grazing + $"; the herder is shearing — {barn.ShornThisYear} of {barn.HerdHead} shorn.";
        }

        if (Clock.Season == Season.Fall && AnimalOf(barn) is { FleecePerHead: > 0 } && barn.ShornThisYear == 0)
        {
            grazing += "; nobody sheared the flock this summer";
        }

        if (HayHeldFor(barn) >= WinterHayWanted(barn))
        {
            return grazing + "; the winter's hay is in.";
        }

        if (barn.WorkerIds.Count == 0)
        {
            return grazing + "; nobody is cutting hay — a barn needs a herder.";
        }

        if (OneHerdsmanIsNotEnough(barn, days))
        {
            int seated = barn.WorkerIds.Count;
            string who = seated == 1 ? "one herder isn't" : $"{NumberWord(seated)} herders aren't";
            return grazing + $"; {who} getting the winter's hay in for {barn.HerdHead} head — {barn.Name} has a place for another: "
                + "raise Herders in Professions.";
        }

        return HayIsShort(barn)
            ? grazing + "; the herder is cutting the pasture."
            : grazing + "; the pasture has been cut over this year.";
    }

    /// <summary>
    /// ⭐ Whether the barn's card says its herdsmen are not getting the winter's hay in (D1216, `laborers-day.md §5`, Joe's <i>"c"</i>):
    /// fall, a herdsman seated and a place empty, hay for fewer days than winter has, and pasture still to cut. Measured on his
    /// Willowdale: one herdsman got 7 of 97 tiles cut the first year and 18 head starved; a second took it to none. His typed
    /// limit is his — this only says so.
    /// </summary>
    internal bool OneHerdsmanIsNotEnough(Workplace barn, int hayDays) =>
        Clock.Season == Season.Fall && barn.WorkerIds.Count > 0 && barn.WorkerIds.Count < barn.Places
        && hayDays < Config.DaysPerSeason && HayIsShort(barn);

    /// <summary>
    /// Whether the village has a trading post or may build one — what a sentence asks before it sends the player to the post (D1381). The
    /// carter teaches the barn and the pen before the town hall (D1106), and the post waits for the hall.
    /// </summary>
    private bool APostCanStand => APostStands || IsUnlocked(BuildingKind.TradingPost);

    /// <summary>
    /// ⭐ An empty barn's sentence (W10, `warm-clothing.md §5.1`; D1046, §11.1 5): what it waits on, in the order the player
    /// meets it — the pick, the post, the post's order, the boat that may carry the kind. It is the card's pointer to the post.
    /// </summary>
    private string SayTheEmptyBarn(Workplace barn, string plural, int tiles, int room)
    {
        // ⭐ 7F (`farmyard.md §4`): a pig barn counts its wooded tiles — the ground its pigs feed on.
        string pasture = AnimalOf(barn) is { Grazes: Grazing.Wood } && barn.HerdKind is not null
            ? $"{tiles} tiles of pasture ({WoodedPastureOf(barn)} wooded) for {room}"
            : $"{tiles} tiles of pasture for {room}";

        // ⭐ Bought and on their way (D1223): the carter's beasts come to the first barn that keeps them, at a season's turn.
        if (BeastsWaitingForABarn(barn.HerdKind) is string waiting)
        {
            return $"No {(barn.HerdKind is null ? "beasts" : plural)} yet — {pasture}; {waiting}";
        }

        if (barn.HerdKind is null)
        {
            string[] plurals = Config.Animals.Select(a => a.Plural).ToArray(); // "cattle, sheep, pigs, hens or goats" since 7F
            string kinds = plurals.Length < 2 ? string.Concat(plurals) : string.Join(", ", plurals[..^1]) + " or " + plurals[^1];
            return $"No beasts yet — {tiles} tiles of pasture; choose what the barn keeps ({kinds})"
                + (APostCanStand ? ", and order them at the trading post." : " — they can be ordered once the town hall stands and a trading post is built.");
        }

        // ⭐ D1335 (Joe's Stonebridge: "i set my barn to pigs, it wouldnt let me accept them"): no room is said before the post, the
        // first thing to fix — the card sent him to an order the post then refused.
        if (room == 0 && AnimalOf(barn) is AnimalRow animal)
        {
            return $"No {plural} yet — {pasture}; {WhyThereIsNoRoom(barn, animal, "this pasture", " — ")}.";
        }

        if (!APostStands)
        {
            return $"No {plural} yet — {pasture}; {plural} come by trade, "
                + (APostCanStand ? "from a trading post on the river." : "once the town hall stands and a trading post is built on the river.");
        }

        int kind = barn.HerdKind.Value;
        var from = new List<string>();
        for (int n = 0; n < Config.Neighbours.Count; n++)
        {
            if (Config.Neighbours[n].HeadMadeOf(kind) > 0 && Config.Neighbours[n].Direction != NeighbourDirection.Overland)
            {
                from.Add(NeighbourName(n));
            }
        }

        return from.Count == 0 ? $"No {plural} yet — {pasture}; no neighbour the boats come from keeps {plural}."
            : TradeBuyHeadOf(kind) is int order
            ? $"No {plural} yet — {pasture}; the post's order asks for up to {order}, and the next boat from "
              + $"{string.Join(" or ", from)} with {plural} brings them, as far as what is for sale at the post pays."
            : $"No {plural} yet — {pasture}; {plural} come by boat, now and then — set an order for them at the trading post.";
    }

    /// <summary>
    /// ⭐ Why a barn's pasture holds none of its kind, and what to do (D1335) — <i>"pigs root in woodland, 3 wooded tiles a head, and
    /// this pasture has 2 — paint it over trees"</i>; for any other kind the tiles it wants. A fenced pasture cannot be repainted
    /// (D598), so the fence comes down first. Said by the barn's card and by the post's refusal, in one place.
    /// </summary>
    internal string WhyThereIsNoRoom(Workplace barn, AnimalRow animal, string itsPasture, string then)
    {
        bool woods = animal.Grazes == Grazing.Wood;
        string fix = woods ? "paint it over trees" : "paint more";
        if (barn.FencedTiles.Count > 0)
        {
            fix = "take the fence down, then " + fix;
        }

        return woods
            ? $"{animal.Plural} root in woodland, {animal.PastureTilesPerHead} wooded tiles a head, and {itsPasture} has {GrazedTilesOf(barn)}{then}{fix}"
            : $"{animal.Plural} want {animal.PastureTilesPerHead} tiles of pasture a head, and {itsPasture} has {GrazedTilesOf(barn)}{then}{fix}";
    }

    /// <summary>Whether the post orders beasts of any kind (D595; D1046 per kind) — the post's sentence counts it as buying.</summary>
    private bool AnyHeadOrdered()
    {
        for (int kind = 0; kind < Config.Animals.Count; kind++)
        {
            if (TradeBuyHeadOf(kind) is not null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Set how much of a good the post should hold, ready to trade (a player input; null clears it — Joe's <i>"stock N at the
    /// post"</i>, D1361). ⛔ Refused on a
    /// good the post is set to buy: one good cannot be bought and sold at once (D595 — a boat never leaves a good the
    /// village sells).
    /// </summary>
    public PlacementVerdict SetTradeKeep(Goods goods, int? keep)
    {
        ChangedOutsideTheTick();
        if (keep is not null && TradeBuy.For(goods) is not null)
        {
            return PlacementVerdict.No(
                $"The post is set to buy {GoodsCatalog.NameOf(goods)} — clear that first; a good is bought or sold, not both.");
        }

        TradeKeep.Set(goods, keep);
        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// Set how much of a good the post buys up to (a player input; null clears it). ⛔ Refused on a good the village sells;
    /// warned on a good no boat brings (only a river neighbour's boat calls — the overland town has no trader of its own, W11's `caravan.md §5.7`).
    /// </summary>
    public PlacementVerdict SetTradeBuy(Goods goods, int? upTo)
    {
        ChangedOutsideTheTick();
        if (upTo is not null && TradeKeep.For(goods) is not null)
        {
            return PlacementVerdict.No(
                $"The village sells {GoodsCatalog.NameOf(goods)} — clear what the post holds of it first; a good is bought or sold, not both.");
        }

        TradeBuy.Set(goods, upTo);
        return upTo is not null && NoBoatBrings(goods) is string why ? PlacementVerdict.Yes(why) : PlacementVerdict.Fine;
    }

    /// <summary>
    /// Why no boat will bring a good — no neighbour on the river makes it — or null when one may. ⭐ One copy of the words (Joe,
    /// D1079: <i>"(a), keep today's wording for now"</i>): the warning when its order is set, and the order's Purchase row. Its
    /// "… the order waits for carts" went with W11 (D1106, `caravan.md §5.7`, his yes D1105): no carts come for an order now.
    /// </summary>
    public string? NoBoatBrings(Goods goods) => ABoatCanBring(goods)
        ? null
        : $"No neighbour on the river makes {GoodsCatalog.NameOf(goods)}, so no boat will bring it.";

    /// <summary>Whether a neighbour on the river makes this good — so a boat may carry it.</summary>
    public bool ABoatCanBring(Goods goods)
    {
        foreach (NeighbourRow row in Config.Neighbours)
        {
            if (row.Direction == NeighbourDirection.Overland)
            {
                continue;
            }

            foreach (MaterialCost made in row.Makes)
            {
                if (made.Goods == goods)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// ⭐ The region in the village's words (`trade.md §4.2`, commit 7: the region panel) — one paragraph a neighbour, its
    /// name beside it: which way it lies, what it has plenty of and is running low on, what it is short of, and the rates
    /// for the village's own orders, each with its reason (<see cref="SayTheRate"/>). Empty while the region sleeps.
    /// </summary>
    /// <remarks>
    /// Read from the neighbours' stocks as they stand: a make at or above its size is plenty and below it running low; a
    /// want below its size is short and at or above it enough — the same lines <see cref="SayTheRate"/> draws. Derived,
    /// never hashed (D335).
    /// </remarks>
    public IReadOnlyList<(string Name, string Words)> SayTheRegion()
    {
        var said = new List<(string Name, string Words)>();
        bool toldHowToOrder = false;
        if (RegionAwakeSince == 0UL)
        {
            return said;
        }

        bool woolKnown = WoolIsKnown(); // once a call, not once a good: a walk of the workplaces

        for (int n = 0; n < Config.Neighbours.Count; n++)
        {
            NeighbourRow row = Config.Neighbours[n];
            NeighbourStock stock = NeighbourStocks[n];
            var plenty = new List<string>();
            var low = new List<string>();
            var shortOf = new List<string>();
            var enough = new List<string>();
            foreach (MaterialCost made in row.Makes)
            {
                if (!woolKnown && WaitsOnTheFirstSheep(made.Goods))
                {
                    continue; // W10, call 8: the hills' wool and wool coats are nowhere until the first sheep
                }

                (stock.Held[(int)made.Goods] >= made.Amount ? plenty : low).Add(GoodsCatalog.ShownNameOf(made.Goods));
            }

            for (int kind = 0; kind < Config.Animals.Count; kind++)
            {
                if (row.HeadMadeOf(kind) is int size and > 0)
                {
                    (stock.HeadOf(kind) >= size ? plenty : low).Add(Config.Animals[kind].Plural);
                }
            }

            foreach (MaterialCost wanted in row.Wants)
            {
                if (!woolKnown && WaitsOnTheFirstSheep(wanted.Goods))
                {
                    continue;
                }

                (stock.Held[(int)wanted.Goods] < wanted.Amount ? shortOf : enough).Add(GoodsCatalog.ShownNameOf(wanted.Goods));
            }

            var words = new List<string>
            {
                row.Direction switch
                {
                    NeighbourDirection.Upriver => "Up the river.",
                    NeighbourDirection.Downriver => "Down the river.",
                    _ => "Overland.",
                },
            };
            AddIfAny(words, "Has plenty of", plenty);
            AddIfAny(words, "Running low on", low);
            AddIfAny(words, "Short of", shortOf);
            AddIfAny(words, "Has enough", enough);

            var rates = new List<string>();

            // ⭐ What it gives for each good the village sells, with why (`trade-economy.md §6.2`, D1363) — its first line, the
            // sentence; the sum is the Trade tab's tooltip.
            if (TradeBuy.AnySet)
            {
                for (int sell = 0; sell < TradeKeep.Slots; sell++)
                {
                    if (TradeKeep.For((Goods)sell) is not null && SayTheOffer(n, (Goods)sell) is string offer)
                    {
                        rates.Add(offer[..offer.IndexOf('\n', StringComparison.Ordinal)]);
                    }
                }
            }

            for (int sell = 0; sell < TradeKeep.Slots; sell++)
            {
                for (int buy = 0; buy < TradeBuy.Slots; buy++)
                {
                    if (TradeKeep.For((Goods)sell) is not null && TradeBuy.For((Goods)buy) is not null
                        && SayTheRate(n, (Goods)sell, (Goods)buy) is string rate)
                    {
                        rates.Add(rate);
                    }
                }
            }

            bool ordered = TradeKeep.AnySet && TradeBuy.AnySet;

            // ⭐ HOW TO GET RATES, SAID ONCE (the screens review, finding 31, D1286): every river neighbour's paragraph ended with
            // the same sentence. The first says it; the others say nothing until the village orders.
            string? last = row.Direction == NeighbourDirection.Overland
                ? "No trader of its own comes to the village — only the wandering carter's road passes through it." // W11, §5.7
                : !ordered
                    ? toldHowToOrder ? null : "Set what the village sells and what it buys at the post, and each neighbour's rates are said here."
                    : rates.Count == 0
                        ? "It wants none of what the village sells, or makes none of what it buys."
                        : string.Join(" ", rates);
            toldHowToOrder |= row.Direction != NeighbourDirection.Overland && !ordered;
            if (last is not null)
            {
                words.Add(last);
            }

            said.Add((NeighbourName(n), string.Join(" ", words)));
        }

        return said;

        static void AddIfAny(List<string> words, string lead, List<string> goods)
        {
            if (goods.Count > 0)
            {
                words.Add($"{lead} {ListedTogether(goods)}.");
            }
        }

        static string ListedTogether(List<string> goods) =>
            goods.Count == 1 ? goods[0] : string.Join(", ", goods.Take(goods.Count - 1)) + " and " + goods[^1];
    }

    /// <summary>
    /// The region in a line a neighbour, for the top of the post's window (Joe, D607: the window had <i>"no region"</i>):
    /// <i>"Ashbourne, up the river — plenty of logs, stone and iron; short of wheat and bread."</i> The full words, with
    /// the rates, are <see cref="SayTheRegion"/>'s. One line saying when it wakes while the region sleeps.
    /// </summary>
    public IReadOnlyList<string> SayTheRegionInBrief()
    {
        if (RegionAwakeSince == 0UL)
        {
            return new[] { "The region wakes the season after a trading post stands." };
        }

        var lines = new List<string>();
        bool woolKnown = WoolIsKnown(); // W10, call 8: the hills' wool and wool coats wait on the first sheep
        for (int n = 0; n < Config.Neighbours.Count; n++)
        {
            NeighbourRow row = Config.Neighbours[n];
            NeighbourStock stock = NeighbourStocks[n];
            var plenty = row.Makes.Where(m => stock.Held[(int)m.Goods] >= m.Amount && (woolKnown || !WaitsOnTheFirstSheep(m.Goods)))
                .Select(m => GoodsCatalog.ShownNameOf(m.Goods)).ToList();
            for (int kind = 0; kind < Config.Animals.Count; kind++)
            {
                if (row.HeadMadeOf(kind) is int size and > 0 && stock.HeadOf(kind) >= size)
                {
                    plenty.Add(Config.Animals[kind].Plural);
                }
            }

            var shortOf = row.Wants.Where(w => stock.Held[(int)w.Goods] < w.Amount && (woolKnown || !WaitsOnTheFirstSheep(w.Goods)))
                .Select(w => GoodsCatalog.ShownNameOf(w.Goods)).ToList();
            string where = row.Direction switch
            {
                NeighbourDirection.Upriver => "up the river",
                NeighbourDirection.Downriver => "down the river",
                _ => "overland, no trader of its own",
            };
            var parts = new List<string>();
            if (plenty.Count > 0)
            {
                parts.Add($"plenty of {Together(plenty)}");
            }

            if (shortOf.Count > 0)
            {
                parts.Add($"short of {Together(shortOf)}");
            }

            lines.Add($"{NeighbourName(n)}, {where} — {(parts.Count == 0 ? "nothing to spare and nothing wanted" : string.Join("; ", parts))}.");
        }

        return lines;

        static string Together(List<string> goods) =>
            goods.Count == 1 ? goods[0] : string.Join(", ", goods.Take(goods.Count - 1)) + " and " + goods[^1];
    }

    /// <summary>
    /// What the post's orders will do, in one sentence — the post's window (Joe, D596: <i>"a keep order alone sells
    /// nothing, and the post's window says to set what to buy"</i>).
    /// </summary>
    public string SayWhatThePostWillDo()
    {
        bool selling = TradeKeep.AnySet;
        bool buying = TradeBuy.AnySet || AnyHeadOrdered();
        return (selling, buying) switch
        {
            (true, false) => "Nothing will be sold — a boat pays in goods, not coin. Set what to buy, and the boat takes "
                + "enough of what is for sale to pay for it.",
            (false, true) => "Nothing is for sale to pay with — set how much of a good the post should hold, and the "
                + "merchant carries it down.",
            (true, true) => "The merchant carries each good down until the post holds its number; the next boat takes enough of "
                + "it to pay for what you asked.",
            _ => "Set what the post holds to trade and what it buys — a boat trades one for the other.",
        };
    }
}

using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Core;

public sealed partial class SimWorld
{
    /// <summary>Place names read "a forester's hut"; sometimes one has to start a sentence.</summary>
    private static string Capitalised(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>
    /// Set or clear how much of a good the village should keep (D62).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Always obeyed, and warned about when it is below what the village needs to
    /// live.</b> That is the whole of D62's "derived floor, player ceiling": the economy goes
    /// on deriving the floor, the player sets the ceiling, and a ceiling set under the floor
    /// is a decision with a consequence rather than an error to reject. A game that refuses
    /// the player's number is arguing with them; a game that obeys it silently has killed
    /// them without saying so.
    /// </para>
    /// <para>
    /// <b>The warning fires here, once, when the limit is set</b> — not every tick the
    /// village is short. That is D42's rule about the distance warning happening per brush
    /// stroke rather than per house: one considered sentence, instead of a nag the player
    /// learns to click past.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Tell a store whether it will take a kind of goods. The one door in (D141).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe: <i>"user should be able to set which materials are stored in which buildings."</i>
    /// Routed through the world rather than set on the building, for the reason
    /// <see cref="SetTerrain"/> is (D85): this is hashed state, and state the view can poke
    /// directly is state nothing can guard.
    /// </para>
    /// <para>
    /// <b>⚠️ IT NARROWS ONLY.</b> Asking a granary to take logs is refused rather than obeyed —
    /// what a kind can hold is the model (D32), not a preference. So the verdict says no, and
    /// says why, instead of producing a granary full of timber.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Open, close or empty a store (D389) — the one control on a store's card, and the
    /// Removal tab's <i>Empty</i> tool. A store told to empty with nothing in it is simply closed
    /// (D413): emptied is closed until the player opens it.
    /// </summary>
    public PlacementVerdict SetStocking(StoreBuilding store, Stocking state)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(store);

        // ⭐ Nothing to carry out is nothing to empty (D1256): the founders' chest is in the cart, never its cargo. ⭐ And the click
        // is answered (D1258, Joe: *"clicking "empty" doesnt have any effect"*) — the store closed, as an emptied one is (D413), and
        // why nothing will be carried, which the card and the Removal tab's Empty tool both say in the log.
        if (state == Stocking.Emptying && store.Cargo <= 0)
        {
            string why = WhyNothingIsCarriedOutOf(store);
            if (store.Stocking != Stocking.Closed)
            {
                SetStocking(store, Stocking.Closed);
            }

            return PlacementVerdict.Yes(why);
        }

        if (store.Stocking == state)
        {
            return PlacementVerdict.Fine;
        }

        store.Stocking = state;
        Narrate(state switch
        {
            Stocking.Emptying => $"{store.Name} is being cleared out — its {store.Cargo} goods will be carried to the other stores. {Clock.SeasonAndYear()}.",
            Stocking.Closed => $"{store.Name} is closed to deliveries — it holds {store.Store.Held}, and households still fetch from it. {Clock.SeasonAndYear()}.",
            _ => $"{store.Name} takes deliveries again. {Clock.SeasonAndYear()}.",
        }, LogCategory.Building);
        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// Why an Empty on a store with no cargo carries nothing (D1258): the founders' chest, which only a hut keeps; an empty store; or
    /// goods no other store keeps.
    /// </summary>
    private string WhyNothingIsCarriedOutOf(StoreBuilding store)
    {
        int chest = store.Kind == StoreKind.Cart ? store.Store[Goods.Remedy] : 0;
        if (chest > 0)
        {
            return $"Nothing in {store.Name} goes to a store: what is left is the founders' chest — "
                + $"{Remedies(chest)}, which only a herbalist's hut keeps. {WhoWouldKeepTheChest(store)}";
        }

        return store.Store.Held <= 0
            ? $"{Capitalised(store.Name)} is already empty — there is nothing to carry out. It stays closed until you open it."
            : $"Nothing in {store.Name} goes to another store — what it holds is kept nowhere else. It stays closed until you open it.";
    }

    /// <summary>
    /// The last armful has left a store being emptied: it is <b>closed</b>, and says so once
    /// (D413, reversing D389's reopening). Called from the one errand that carries a store out.
    /// </summary>
    /// <remarks>
    /// Joe, 2026-09-26: *"an 'emptied' store should be 'closed' once it is marked to be emptied and remain closed until the user chooses to open it again."* D389 set it Open, and D412 found what that cost: a store emptied to be MOVED
    /// reopened as the last armful left and was refilled by a delivery the same tick, so the player
    /// could never catch it empty. Closed keeps what it has (nothing) and takes nothing; the player
    /// opens it, or moves it.
    /// </remarks>
    internal void CloseTheEmptiedStore(StoreBuilding store)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (store.Stocking == Stocking.Emptying && store.Cargo <= 0)
        {
            store.Stocking = Stocking.Closed;
            Narrate(SayTheChestStays(store) is null
                ? $"{store.Name} is empty, and stays closed until you open it. {Clock.SeasonAndYear()}."
                : $"{store.Name} is empty but for the founders' chest, and stays closed until you open it. {Clock.SeasonAndYear()}.", LogCategory.Building);
        }
    }

    /// <summary>
    /// ⭐ A group's toggle, or the card's <i>All</i> (D1272, Joe's Ravenscar: <i>"an all on/off toggle and logical category grouping with
    /// its own on/off toggle for each category"</i>): every good in the list this store can ever hold, taken or refused at once; one it can
    /// never hold is passed over, never refused. The last good's verdict is the act's — <i>"will take nothing now"</i> when all are off.
    /// </summary>
    public PlacementVerdict SetStoreAccepts(StoreBuilding store, IReadOnlyList<Goods> goods, bool accepted)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(goods);
        PlacementVerdict said = PlacementVerdict.Yes(string.Empty);
        foreach (Goods good in goods)
        {
            if (store.CanEverHold(good))
            {
                said = SetStoreAccepts(store, good, accepted);
            }
        }

        return said;
    }

    /// <summary>
    /// Take or refuse one good at this store — the row's toggle (D141, D393). ⭐ <b>A row takes every good counted as it</b> (D1337,
    /// Joe: <i>"switching on "meat" takes every kind of meat"</i>): meat with each kind of meat, forage with nuts and roots — read off
    /// the rows (<see cref="GoodsCatalog.HeldWith"/>), never named here. A kind's own switch is its own.
    /// </summary>
    public PlacementVerdict SetStoreAccepts(StoreBuilding store, Goods goods, bool accepted)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(store);

        // Start from "everything this kind can hold", so the first click narrows rather than
        // wiping. A mask of zero means no opinion, and turning one good off has to leave the
        // others on — otherwise the first click would empty the building.
        long mask = store.AllowedGoods;
        if (mask == 0)
        {
            for (int g = 0; g < GoodsCatalog.Count; g++)
            {
                if (store.CanEverHold((Goods)g))
                {
                    mask |= 1L << g;
                }
            }
        }

        // The player has now spoken, and that has to be recorded separately from WHAT they
        // said — otherwise switching off the last good lands back on zero, which means "no
        // opinion", and the store silently starts accepting everything again.
        mask |= StoreBuilding.Spoken;

        long bit = 1L << (int)goods;
        IReadOnlyList<Goods> heldWith = GoodsCatalog.HeldWith(goods);
        for (int i = 0; i < heldWith.Count; i++)
        {
            if (heldWith[i] != goods && store.CanEverHold(heldWith[i]))
            {
                bit |= 1L << (int)heldWith[i];
            }
        }

        if (accepted)
        {
            // The kind is the authority on what is possible, and the player is not.
            if (!store.CanEverHold(goods))
            {
                return PlacementVerdict.No(
                    $"{store.Name} is {WithArticle(store.Kind.ToString().ToLowerInvariant())}, and "
                    + $"{WithArticle(goods.ToString().ToLowerInvariant())} is not something it can hold.");
            }

            mask |= bit;
        }
        else
        {
            mask &= ~bit;
        }

        store.AllowedGoods = mask;

        // Said once, when it is set, rather than nagged every tick — D42's rule.
        if (mask == StoreBuilding.Spoken)
        {
            return PlacementVerdict.Yes(
                $"{store.Name} will take nothing now. Anything carried to it will be set down "
                + "on the ground instead.");
        }

        return PlacementVerdict.Yes(string.Empty);
    }

    /// <summary>
    /// A store's filter with every kind of each row it takes let in (D1337) — an old save's, read once. Untouched (0) stays untouched.
    /// </summary>
    private long TakingEveryKindOfARowTaken(StoreBuilding store)
    {
        long mask = store.AllowedGoods;
        if (mask == 0)
        {
            return 0;
        }

        for (int row = 0; row < GoodsCatalog.Count && row < 62; row++)
        {
            if ((mask & (1L << row)) == 0)
            {
                continue;
            }

            IReadOnlyList<Goods> held = GoodsCatalog.HeldWith((Goods)row);
            for (int i = 0; i < held.Count; i++)
            {
                if ((int)held[i] < 62 && store.CanEverHold(held[i]))
                {
                    mask |= 1L << (int)held[i];
                }
            }
        }

        return mask;
    }

    /// <summary>
    /// Set how much of a good the marketer keeps at <b>this</b> counter (D372, Joe) — the
    /// <see cref="SetStockLimit"/> shape: a verdict, with a warning past what the counter can hold.
    /// </summary>
    /// <remarks>
    /// Refused for anything but a market and for a good a market never holds — the row does not
    /// appear on the card either (`storage-and-distribution.md §14.9.3`). <c>null</c> hands the
    /// good back to the derived number.
    /// </remarks>
    /// <summary>The longest name a player may give a building or a household (D376).</summary>
    public const int NameLengthLimit = 40;

    /// <summary>Give a building the player's name (D376, Joe: *"the ability to rename the building"*).</summary>
    /// <remarks>
    /// Blank hands the name it was born with back; whitespace is trimmed; longer than
    /// <see cref="NameLengthLimit"/> is refused with the reason. The log says so, because a
    /// sentence a season later will use the new name and the player should be able to find where
    /// it came from.
    /// <para>
    /// ⭐ A barn, a market, a market stall and a trading post are a store <b>and</b> a workplace, and the name is the building's: both
    /// halves take it, whichever card it was typed on (D1389; until then the other half kept the old one, and its sentences said it).
    /// </para>
    /// </remarks>
    public PlacementVerdict Rename(StoreBuilding store, string? name)
    {
        ArgumentNullException.ThrowIfNull(store);
        return Rename(name, store.Name, store.BornAs, given =>
        {
            store.Rename(given);
            TheWorkplaceIn(store)?.Rename(given);
        });
    }

    /// <inheritdoc cref="Rename(StoreBuilding, string?)"/>
    public PlacementVerdict Rename(Workplace workplace, string? name)
    {
        ArgumentNullException.ThrowIfNull(workplace);
        return Rename(name, workplace.Name, workplace.BornAs, given =>
        {
            workplace.Rename(given);
            TheStoreIn(workplace)?.Rename(given);
        });
    }

    /// <inheritdoc cref="Rename(StoreBuilding, string?)"/>
    public PlacementVerdict Rename(Household household, string? name)
    {
        ArgumentNullException.ThrowIfNull(household);
        return Rename(name, household.Name, household.BornAs, household.Rename);
    }

    private PlacementVerdict Rename(string? typed, string was, string bornAs, Action<string?> give)
    {
        string trimmed = (typed ?? string.Empty).Trim();
        if (trimmed.Length > NameLengthLimit)
        {
            return PlacementVerdict.No($"A name can be {NameLengthLimit} letters at most; that one is {trimmed.Length}.");
        }

        string? given = trimmed.Length == 0 ? null : trimmed;
        give(given);

        string now = given ?? bornAs;
        if (now != was)
        {
            Log(Logging.LogLevel.Info, "village", $"{was} is called {now} now. {Clock.SeasonAndYear()}.");
        }

        return PlacementVerdict.Fine;
    }

    public PlacementVerdict SetMarketLimit(StoreBuilding market, Goods goods, int? limit)
    {
        ChangedOutsideTheTick();
        ArgumentNullException.ThrowIfNull(market);

        if (market.Kind != StoreKind.Market)
        {
            return PlacementVerdict.No($"{market.Name} is not a market; its limits are the village's (the Stores window).");
        }

        if (!market.CanEverHold(goods))
        {
            return PlacementVerdict.No($"A market never holds {GoodsCatalog.NameOf(goods)}.");
        }

        // ⭐ THE LIMITS MAY NOT ADD UP PAST THE ROOM (D612, Joe: "limit the user from setting a total limit for all items
        // beyond the building's max capacity … add a limit enforcement"). D372 accepted any number and warned past the whole
        // room; now the number is refused, in words, past what the other goods leave. ⚠️ A lowering is always accepted,
        // so a save from before the rule, whose limits already pass the room, can be brought back under it.
        if (limit is int wanted && wanted > market.MostItMayKeep(goods) && wanted > market.KeepsUpTo(goods))
        {
            int most = market.MostItMayKeep(goods);
            string good = GoodsCatalog.NameOf(goods);
            return PlacementVerdict.No(
                $"{market.Name} holds {market.Store.Capacity:N0} in all and its other goods keep {market.Store.Capacity - most:N0} "
                + $"of it, so it can keep {most:N0} {good} at most. Lower another good to make room.");
        }

        market.Limits.Set(goods, limit);
        return PlacementVerdict.Fine;
    }

    /// <summary>
    /// How much of a good the marketer keeps at this counter — the player's limit for this market, or the starting
    /// <c>market_starting_limit</c> out of what is left of the room (D612; <see cref="StoreBuilding.KeepsUpTo"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ THE ONE ANSWER for the restock offer, the load, the counter's room and the labour
    /// quota — four readers of *"is the counter short?"* that D148 and D370 both say must never
    /// carry their own copy of the sum.
    /// </para>
    /// <para>
    /// ⛔ <b>D612 reverses D197's sizing at Joe's word:</b> the derived target was <c>market_stock_per_household</c> × the
    /// occupied households, because a target sized to the building doubled the hauling. Joe: <i>"set the market's starting
    /// limits to 1000 for each item"</i> — flat, and measured before it shipped (`storage-and-distribution.md §14.9.3`).
    /// </para>
    /// </remarks>
    public int MarketStockLimit(StoreBuilding market, Goods goods)
    {
        ArgumentNullException.ThrowIfNull(market);
        return market.KeepsUpTo(goods);
    }

    /// <summary>
    /// A market is told the starting limit and what the village knows of (D612) — on every road a store enters the world
    /// by: raised, founded, loaded. Derived, so a load sets it as the raise did and the hash never sees it.
    /// </summary>
    private StoreBuilding KnowItsGoods(StoreBuilding store)
    {
        if (store.Kind == StoreKind.Market)
        {
            // ⭐ A stall keeps half the market's a good (W14, D839) — by the building it was raised as.
            store.StartingLimit = store.RaisedAs == BuildingKind.MarketStall ? Config.MarketStallStartingLimit : Config.MarketStartingLimit;
            store.Knows = KnowsOf;
        }

        return store;
    }

    /// <summary>
    /// Whether this counter is short of a good by at least an armful, under its limit, with a
    /// storehouse somewhere holding some — <b>a restock errand exists</b> (D372).
    /// </summary>
    /// <remarks>
    /// Asked by the marketer's plan and by <see cref="World.LabourQuota.MarketersWanted"/> — one
    /// predicate, both callers, the lesson of D185 (a leg the quota did not count never ran).
    /// Reachability is the plan's to check from where the marketer stands; here the question is
    /// whether the errand exists at all.
    /// </remarks>
    /// <summary>Whether any good a market holds is short at this counter — a restock errand exists (D372).</summary>
    public bool CounterWantsStocking(StoreBuilding market)
    {
        ArgumentNullException.ThrowIfNull(market);

        if (market.Kind != StoreKind.Market)
        {
            return false;
        }

        // ⭐ A read: what the village knows is held still through it (D1284).
        using KnowledgeHold held = HoldWhatTheVillageKnows();
        for (int id = 0; id < GoodsCatalog.Count; id++)
        {
            var goods = (Goods)id;
            if (GoodsCatalog.StoredBy(goods, StoreKind.Market) && CounterShortOf(market, goods))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The standing market or post on a store's tile that can own a handcart (`handcart.md §13.2`), or null.</summary>
    /// <remarks>A scan of the workplaces, asked only while <c>restock_short_armfuls_with_cart</c> is above one (§13.2c).</remarks>
    private Workplace? TheCartOwnerAt(StoreBuilding store)
    {
        for (int i = 0; i < Workplaces.Count; i++)
        {
            Workplace works = Workplaces[i];
            if (works.IsACartOwner && works.Tile == store.Tile)
            {
                return works;
            }
        }

        return null;
    }

    public bool CounterShortOf(StoreBuilding market, Goods goods)
    {
        ArgumentNullException.ThrowIfNull(market);

        if (market.Kind != StoreKind.Market || !market.CanEverHold(goods) || !market.Accepts(goods))
        {
            return false;
        }

        // The counter's room for this good, by the one door (D612): its limit less what it holds, within the building.
        // ⭐ UNDER A CART THE COUNTER MAY RUN DOWN FURTHER FIRST (`handcart.md §13.2c`, D700): a market that owns a handcart
        // is short only with room for `restock_short_armfuls_with_cart` armfuls — 3 as shipped since D707 (1 is this rule to the letter)
        // (D696 measured a carted trip arriving to a shortfall of an armful and a bit, carrying 86–106 of 240); the number
        // was Joe's, left to Claude (D707). The scan for the owner runs only when the number is above one — a walk of the workplaces, not a rebuild.
        int armful = Config.CarryCapacity;
        if (Config.RestockShortArmfulsWithCart > 1 && TheCartOwnerAt(market) is { HandcartUses: > 0 })
        {
            armful *= Config.RestockShortArmfulsWithCart;
        }

        if (market.RoomFor(goods) < armful)
        {
            return false;
        }

        for (int i = 0; i < StoreBuildings.Count; i++)
        {
            StoreBuilding store = StoreBuildings[i];
            if (store.IsStorage && store.Store[goods] > 0)
            {
                return true;
            }
        }

        return false;
    }
}

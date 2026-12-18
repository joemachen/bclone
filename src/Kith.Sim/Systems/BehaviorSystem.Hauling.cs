using Kith.Sim.Core;
using Kith.Sim.Logging;
using Kith.Sim.World;

namespace Kith.Sim.Systems;

public sealed partial class BehaviorSystem
{
    /// <summary>
    /// The one good a trip is <em>for</em>, when somebody is holding more than one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Lowest good id first, which is food, then logs, then firewood</b> — exactly the order
    /// the three-way conditional this replaces asked in, so nothing about the built-in six moves
    /// for the generalisation (D211). What changes is that a seventh good has an answer at all:
    /// the old chain ended in <c>: Goods.Firewood</c>, so somebody carrying nothing but stone was
    /// walked to a store picked for firewood.
    /// </para>
    /// <para>
    /// <b>Empty arms answer <see cref="Goods.Produce"/></b>, as the old chain's fallback answered
    /// firewood: no caller asks this without a load, and a destination for nothing is spent on
    /// nothing either way.
    /// </para>
    /// </remarks>
    private static Goods TheLoad(Villager villager)
    {
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            if (villager.Carried[(Goods)g] > 0)
            {
                return (Goods)g;
            }
        }

        return Goods.Produce;
    }

    /// <summary>Where a load in someone's arms is going.</summary>
    /// <remarks>
    /// Decided by what they are carrying rather than remembered on the villager: food
    /// goes to the granary, materials to the warehouse, and there is no third answer to get
    /// out of step (D32).
    /// </remarks>
    private static StoreBuilding? StoreForTheLoad(SimWorld world, Villager villager)
    {
        // A TRADER puts it down at the nearest counter that will take it, which is
        // usually the market — and that is the only way the market ever gets stocked,
        // since nothing else in the village has a reason to walk goods there. Without
        // it the market is a building with an empty shelf: households cannot fetch
        // from it, so it shortens nobody's errand and is decoration.
        //
        // Producers are deliberately NOT given this rule. A forager's harvest goes to
        // the granary by name, because the birth gate reads the granary specifically —
        // let the day's gathering land wherever happens to be closest and the village's
        // population ceiling starts depending on where people were standing.
        //
        // ⛔ AND THE COUNTER ONLY TAKES WHAT THE VILLAGE NEEDS (D358). A forager mid-haul with a
        // day's gathering was re-seated as marketer by the allocator and, now a trader, put the
        // whole 91 into the market — the D199 dumping ground by the side door, and it opened the
        // first time desire paths moved the walk's clock so the two ticks lined up. The market's
        // stock is derived from the homes it serves (`MarketStockWanted`); a load that would take it
        // past that goes where a producer's would, whoever is carrying it.
        if (WorkplaceOf(world, villager)?.Kind == JobKind.Marketer)
        {
            Goods carrying = TheLoad(villager);
            StoreBuilding? nearest = NearestCounterWithRoomFor(
                world, villager.Tile, carrying, villager.Carried[carrying]);
            if (nearest is not null)
            {
                return nearest;
            }
        }

        // A producer takes their load to the nearest building OF THE RIGHT KIND, which
        // with one of each is exactly what it did before.
        //
        // Kind still matters, and that is the half worth keeping: a forager's harvest
        // goes to a GRANARY rather than to whatever store is closest, because the birth
        // gate reads granaries. Letting the day's gathering land in the market would
        // make the village's population ceiling depend on where somebody was standing.
        // ⛔ ANYTHING EDIBLE GOES TO A GRANARY, NOT JUST `Goods.Produce`. This read
        // `load == Goods.Produce`, which was correct while food was one good and became a trap the
        // moment a fisher carried a catch: fish is stored by granary, market and cart and NOT by
        // a warehouse, so a fisherman sent to find a warehouse would have walked home holding it.
        // ⭐ The reason for preferring a granary is unchanged and is the reason this is not a
        // tidiness rule — **the birth gate reads granaries** (D33), so letting a day's food land
        // in the market would make the village's population ceiling depend on where somebody
        // happened to be standing.
        Goods load = TheLoad(villager);
        StoreKind wanted = world.GoodsCatalog.Edible(load) ? StoreKind.Granary : StoreKind.Warehouse;

        // THE PREFERRED KIND FIRST, THEN ANYWHERE THAT WILL TAKE IT (D76).
        //
        // The preference is the part worth keeping and is not a tidiness rule: a forager's
        // harvest belongs in a GRANARY because the birth gate reads granaries, and letting
        // the day's gathering land in the market would make the village's population ceiling
        // depend on where somebody happened to be standing (D33).
        //
        // But a preference that cannot be satisfied must not become a refusal, which is what
        // it was: with no warehouse built, a villager holding logs found nothing and this method
        // fell through to the cart by name — one more place that had to be told about each
        // new store. Asking "what will take this?" needs telling about none of them.
        //
        // ⭐ AND ROOM OUTRANKS KIND ONCE THE PREFERRED KIND IS FULL (D96). The middle arm
        // used to be `FirstOfKind(wanted)`, which returns a store of the right kind
        // WHATEVER ITS STATE — so a forager holding berries with every granary full was
        // sent to a full granary while the market stood half empty. That was merely wasteful
        // while the load then evaporated; with goods able to be set down it is a loop: put
        // the food down at the granary door, pick it up again as a spare hand, walk nowhere,
        // put it down again, forever.
        //
        // ⛔ D96 saw the loop and left `FirstOfKind` as the arm below anyway, for D48's case (the
        // only granary across the water). D370 closed the loop at the other end — the fetch asks
        // storage only — and kept the walk to the nearest storage's door (nearest, not first of
        // kind), because a heap at the door is food a tile from the shelf; measured, below.
        // ⛔⛔ AND NEVER THE MARKET, WHICH IS A DISTRIBUTION BUILDING (D199, Joe: *"I want to
        // separate the actual storage buildings — storage pile, granary, warehouse, warehouse — from
        // the market"*). The two fallbacks here ask *"what will take this?"* rather than naming
        // kinds — deliberately, so a new store needs telling nothing — and the market accepts
        // food and firewood. **So a full granary quietly turned the market into the overflow
        // store**: measured over thirty years it sat 600 above what the village's homes need,
        // with none of it carried there on purpose. That is exactly what
        // `market_stock_per_household`'s own comment forbids — *"a short trip, not a second
        // granary."*
        //
        // ⭐ A MARKETER IS UNAFFECTED, because the branch at the top of this method returns
        // before here: a trader may still stock the market and still empty a dead family's
        // larder into it. **The rule is about who is carrying, not about what is carried** —
        // which is what lets household overflow keep arriving there (§14.3's "in" direction is
        // a marketer's leg too).
        // ⛔⛔ AND IT ASKS `Accepts`, WHICH IT DID NOT FOR MONTHS — THE MOST EXPENSIVE BUG THIS
        // PROJECT HAS HAD (2026-08-27, found in Joe's own audit trail at Year 44).
        //
        // `NearestStore` matches on KIND and fullness and never asks what a store will take.
        // Every other finder asks — `NearestStoreAccepting` does, and so does
        // `SimWorld.NearestGroundStack`. **Two finders that disagree about where a good may go**
        // is a livelock rather than an inefficiency:
        //
        //   1. the armful is sent to the warehouse, unasked whether the warehouse takes it;
        //   2. `ArriveAt` asks per good, and the warehouse REFUSES it;
        //   3. `SetDownWhereTheyStand` leaves a heap at the warehouse's own door;
        //   4. `NearestGroundStack` — which DOES ask — sees the pile has room and calls that
        //      heap worth fetching;
        //   5. somebody fetches it, lands back here, and is sent to the same warehouse. Goto 2.
        //
        // ⚠️ **It cost the whole village, not one walk.** Tidying outranked clearing, so the
        // loop ate every spare hand: painted ground stopped being cleared after **Year 3**, and
        // a granary marked out in Year 23 was still an unbuilt site twenty-one years later, in
        // silence. Measured in his log: ~15,000 fetch trips, 1,439 of them to a single tile in
        // the last 900 ticks, by fourteen different villagers.
        //
        // The kind preference above is untouched and still first — a forager's harvest still
        // belongs in a granary. This only stops the preference outranking possibility.
        StoreBuilding? proper =
            world.NearestStore(
                villager.Tile, wanted, store => store.HasRoomFor(load))
            ?? world.NearestStorageWithRoomFor(villager.Tile, load);

        if (proper is not null)
        {
            return proper;
        }

        // ⭐⭐ NOWHERE HAS ROOM: THE LOAD STILL GOES TO THE NEAREST STORAGE, AND IS SET DOWN AT ITS
        // DOOR (D370 — measured, and the first draft got this wrong). The bounce Joe watched —
        // *"villagers constantly bounce back and forth between their home and the granary"* — was
        // never this walk; it was the FETCH: `NearestGroundStack` asked whether any store had room,
        // the market said yes, a spare hand picked the door-heap up, this method sent it back to
        // the full granary, and round again. That fetch now asks `SomewhereToPut` (storage only),
        // so a heap at a full door stays put until room appears — and then it is a tile from the
        // shelf. The first draft dropped this arm too and set loads down where the carrier stood:
        // six played openings fell **43 → 38 people and starved 22 → 31**, because a day's
        // gathering set down at the far edge of a wood is food nobody walks out for until a
        // laborer happens to, while a heap at the granary's door is in the granary the tick a
        // larder takes from it. Joe: *"they should just drop it on the ground until there is more
        // storage available"* — at the store, where it is seen and where it is next needed.
        // (D48/D80's *"somewhere to walk beats a stack trace"* arm, kept for a better reason.)
        StoreBuilding? nearestStorage =
            world.NearestStoreAccepting(villager.Tile, load, static store => store.IsStorage);
        if (nearestStorage is null && world.TheCart is StoreBuilding cart && cart.Accepts(load))
        {
            nearestStorage = cart;
        }

        if (nearestStorage is not null)
        {
            return nearestStorage;
        }

        // GENUINELY NOWHERE, AND THAT IS NO LONGER AN INVARIANT VIOLATION (D96).
        //
        // This threw — "every village must have somewhere to put things" — and that was
        // true only while every village did. A founding whose cart will not take timber is
        // a village with nowhere to put logs until it clears ground for a pile, which is
        // the whole shape of Joe's opening, so the throw would fire on the intended path.
        //
        // Null instead, and the caller sets the load down where they are standing. A
        // village whose stores are all full is a village with a PROBLEM, not a broken
        // world — D80's own words, one level further down than it applied them. Said out
        // loud rather than swallowed (METHODOLOGY §4); the heap is on the map either way.
        if (world.Logs(LogLevel.Debug))
        {
            world.Log(LogLevel.Debug, "goods",
                $"{villager.Name} has {load} and nowhere in the village will take it — "
                + $"setting it down at {villager.Tile}. {world.Clock}.");
        }

        return null;
    }

    /// <summary>
    /// Put everything in somebody's arms down where they are standing (D96).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Last resort, and the only three callers are the three that have just been told
    /// there is nowhere.</b> Setting down is never a choice — that is the second of D96's
    /// two restraints, and together with supply-invisibility it says one thing: the ground
    /// is where goods <em>end up</em>, never where they are <em>kept</em>.
    /// </para>
    /// <para>
    /// <b>It is also the conservation rule finally being kept.</b> <c>Stockpile.Add</c>
    /// returns what actually fitted and its own remarks say the return value must not be
    /// ignored; <c>ArriveAt</c> ignored it and zeroed the arms, so a load that arrived at a
    /// full store was silently destroyed. Measured over fifty years, both configs spend
    /// roughly a quarter of their ticks with some store full. <b>A heap you can see and
    /// send somebody to fetch is the honest end of that walk.</b>
    /// </para>
    /// </remarks>
    /// <summary>Set off for wherever this load can go — or set it down, if nowhere can.</summary>
    /// <remarks>
    /// The felling and clearing branches both end here. A forester who has just cut timber
    /// the village has nowhere to put leaves it <b>at the stump</b>, which is what a person
    /// does and is the bootstrap D95 needed: the founding can always start moving material,
    /// whether or not a store exists yet.
    /// </remarks>
    private static void HaulOrSetDown(SimWorld world, Villager villager)
    {
        if (StoreForTheLoad(world, villager) is StoreBuilding destination)
        {
            Travel(world, villager, destination.Position, VillagerState.HaulingToStore);
            return;
        }

        SetDownWhereTheyStand(world, villager);
        GoHome(world, villager);
    }

    private static void SetDownWhereTheyStand(SimWorld world, Villager villager)
    {
        // Every good, by index (D211). This named three, so a villager holding stone put down
        // nothing and walked away still holding it — the conservation rule's last line of
        // defence, silent about half the catalogue.
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            var goods = (Goods)g;
            int held = villager.Carried.TakeAll(goods);
            if (held > 0)
            {
                world.SetDown(villager.Tile, goods, held);
            }
        }
    }

    /// <summary>The nearest store holding a full batch of logs, or null.</summary>
    /// <remarks>
    /// <para>
    /// Asked from the HUT rather than from the woodcutter, because the walk that
    /// matters is the one between the yard and the work — that adjacency is what makes
    /// splitting a job rather than a teleport (D30).
    /// </para>
    /// <para>
    /// <b>Asked by what holds logs, not by which building does (D76).</b> This line named
    /// <see cref="StoreKind.Warehouse"/> and was the fourth site of one bug: Joe marked a
    /// woodcutter's hut, marked no warehouse, and the hut reported <em>"no logs here to split"</em>
    /// while four hundred logs sat in the cart. His village froze around a working hut it
    /// could not feed.
    /// </para>
    /// </remarks>
    private static StoreBuilding? NearestStoreWithLogs(SimWorld world, GridPos hut, int batch) =>
        world.NearestStoreAccepting(hut, Goods.Logs, store => store.Store.Logs >= batch);

    /// <summary>The nearest store that will take this good and has room, or null.</summary>
    /// <summary>
    /// A trader's counter: the nearest store that takes the load — but a MARKET only if the load
    /// leaves it at or under what the village needs of that good (D199, D358).
    /// </summary>
    private static StoreBuilding? NearestCounterWithRoomFor(
        SimWorld world, GridPos from, Goods goods, int amount)
    {
        StoreBuilding? best = null;
        int bestCost = int.MaxValue;

        for (int i = 0; i < world.StoreBuildings.Count; i++)
        {
            StoreBuilding store = world.StoreBuildings[i];
            if (!store.HasRoomFor(goods))
            {
                continue;
            }

            // A counter only up to ITS limit (D358(a), D372) — the player's or the derived one.
            if (store.Kind == StoreKind.Market
                && HeldOf(store.Store, goods) + amount > world.MarketStockLimit(store, goods))
            {
                continue;
            }

            int cost = world.TravelCost.TicksBetween(from, store.Tile);
            if (cost < bestCost)
            {
                bestCost = cost;
                best = store;
            }
        }

        return best;
    }

    /// <summary>
    /// Go and clear the nearest painted tile, if the village has asked for any.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Never for a child</b> — this is work, not carrying, which is the line D77 drew
    /// when it let children fetch.
    /// </para>
    /// <para>
    /// <b>The tile is remembered on the villager</b> rather than recomputed each step, for
    /// the reason <see cref="Villager.ErrandX"/> already records: the nearest tile is judged
    /// from where somebody is standing, so re-deciding while walking lets them shuttle
    /// between two trees forever without reaching either.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Go and fetch a load somebody left on the ground, if any is worth fetching (D96).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Never for a child</b> and never while already carrying: a pair of arms holds one
    /// load, and picking up a heap on top of a load is how goods get double-counted.
    /// </para>
    /// <para>
    /// <b>Only a heap a store would actually take</b> — the condition lives in
    /// <see cref="SimWorld.NearestGroundStack"/> and is what stops somebody shuttling a load
    /// back and forth to a full warehouse. A village with no room leaves its heaps alone, and
    /// tidies up when it has somewhere to tidy into.
    /// </para>
    /// <para>
    /// <b>The heap is remembered on the villager</b>, like a painted tile and for the reason
    /// <see cref="Villager.ErrandX"/> records: the nearest heap is judged from where somebody
    /// is standing, so re-deciding while walking lets them shuttle between two heaps forever
    /// without reaching either.
    /// </para>
    /// </remarks>
    private static bool TryTidyGround(SimWorld world, Villager villager)
    {
        if (!villager.CanWork || villager.IsCarrying)
        {
            return false;
        }

        GroundStack? stack = world.NearestGroundStack(villager.Tile);
        if (stack is null)
        {
            return false;
        }

        villager.ErrandX = stack.Position.X;
        villager.ErrandY = stack.Position.Y;
        villager.State = VillagerState.TidyingGround;
        Travel(world, villager, stack.Position, VillagerState.TidyingGround);
        return true;
    }

    /// <summary>Standing on a heap: pick up an armful and take it to a store.</summary>
    /// <remarks>
    /// <b>One armful, like every other trip</b> (<c>carry_capacity</c>). That is what stops
    /// tidying being a teleport with extra steps — the same rule that makes a household's
    /// fetch a real journey (D32), applied to the mess.
    /// </remarks>
    /// <summary>
    /// ⭐⭐ Spare hands carry food out of a full buffer — <b>the lodge does not get to starve the
    /// village</b> (D362).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe's game, 2026-09-12: seven hunts filled the lodge, `FoodTheVillageHolds` counted it
    /// (D161, rightly), every food producer stood down, and the only carrier was one marketer at
    /// forty an armful — fifteen people rested for two years while the granaries drained, and
    /// thirteen starved beside 1,780 meat. A buffer is a pass-through; when the marketer cannot keep
    /// it one, the spare hands do, the way they carry a load left on the ground.
    /// </para>
    /// <para>
    /// Nearest buffer worth clearing (`BufferWorthClearing` — an armful of food and a store with
    /// room), off the one cost field. Offered after the ground and before the harvest, because a
    /// load already carried and put down is nearer to being eaten than a tree.
    /// </para>
    /// </remarks>
    /// <summary>
    /// ⭐⭐ A producer carries an armful out of their own hut when it cannot take another load
    /// (D370) — <b>the buffer is theirs first, the marketer's second, and nobody else's</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Joe, watching a new fishing hut: *"so many villagers ran there to empty it. that is strange!
    /// it should only be 1) the fisherman (when its full) and 2) the marketer (when they have
    /// nothing more pressing). it is first and foremost the fisherman's job."* This replaces
    /// D362's `TryClearABuffer`, which any spare hand reached from six places in `Decide` with no
    /// claim on the hut — a cast of 280 fish is seven armfuls, so seven people came.
    /// </para>
    /// <para>
    /// The hut must be worth clearing (an armful, and storage with room — the one predicate) and
    /// nobody else may already be walking to it. While the village still wants more food the
    /// producer's trade comes first and the buffer is cleared only when the hut cannot take
    /// another load (<paramref name="onlyWhenFull"/>); once the food is enough there is nothing
    /// better to do and every armful goes out — a producer the player keeps seated past the food
    /// limit (a pinned trade, a job limit) drains the hut. Arrival is <c>TakeFromTheBuffer</c>, an
    /// armful to the nearest storage with room.
    /// </para>
    /// </remarks>
    private static bool TryClearOwnBuffer(SimWorld world, Villager villager, Workplace hut, bool onlyWhenFull)
    {
        if (!villager.CanWork || villager.IsCarrying || hut.IsSite)
        {
            return false;
        }

        // ⭐ EVERY HAND AT ONCE WHILE THE BUFFER IS SWOLLEN (D683). D370's one claim per hut was written
        // for a buffer of about one armful, where a second walker finds it empty; Joe's lodge held
        // fifty-five armfuls and one hunter drained it a trip at a time over years while two sat idle.
        // While the hut holds an armful for every seated hand (`EveryHandMayCarry`) the claim is not
        // asked; the marketer's single claim in `PlanMarketErrand` is unchanged.
        if ((onlyWhenFull && !world.HutCannotTakeAnotherLoad(hut))
            || !world.BufferWorthClearing(hut)
            || (!world.EveryHandMayCarry(hut) && world.SomebodyIsClearing(hut.Tile)))
        {
            return false;
        }

        villager.WorkNote = string.Empty;
        villager.ErrandX = hut.Tile.X;
        villager.ErrandY = hut.Tile.Y;
        villager.State = VillagerState.ClearingABuffer;
        Travel(world, villager, hut.Position, VillagerState.ClearingABuffer);
        return true;
    }

    /// <summary>
    /// ⭐⭐ A LABORER CARRIES A SWOLLEN BUFFER NOBODY IS WALKING TO — ONE CLAIM A HUT (D1184, `food-reaches-the-table.md §3.3`).
    /// </summary>
    /// <remarks>
    /// <para>
    /// D370 kept every spare hand off every buffer (Joe: <i>"it should only be 1) the fisherman (when its full) and 2) the
    /// marketer"</i>), because D362 had sent seven people to one cast with no claim on the hut. Joe's Willowdale paid for it at the
    /// other end: 21,600 meat in barn 1, one herdsman carrying it after the herd's work (4 trips in 3 years), 27 laborers walking
    /// forty ticks to the far woods for an armful of logs. His yes to the findings' fix 1 named this: a laborer carries a swollen
    /// buffer nobody is clearing, one claim a hut — the claim is what D370 feared the lack of.
    /// </para>
    /// <para>
    /// A laborer only — no job; a job-holder who declined their trade this tick was half of D370's crowd. The nearest swollen buffer
    /// (<see cref="SimWorld.BufferIsSwollen"/>, every kind), worth clearing (an armful and storage with room), that nobody is walking
    /// to (<see cref="SimWorld.SomebodyIsClearing"/> — the producer's, the marketer's or another laborer's claim). Arrival is
    /// <c>TakeFromTheBuffer</c>, an armful to the nearest storage, as anyone's.
    /// </para>
    /// </remarks>
    private static bool TryCarryASwollenBuffer(SimWorld world, Villager villager)
    {
        if (!villager.IsLaborer || villager.IsCarrying)
        {
            return false;
        }

        Workplace? nearest = null;
        int best = int.MaxValue;
        for (int i = 0; i < world.Workplaces.Count; i++)
        {
            Workplace hut = world.Workplaces[i];
            // ⭐ One claim a hut; a buffer over its room one a room's worth (D1189) — Willowdale's barn of 21,600 takes eight.
            if (!world.LaborersMayCarry(hut) || !world.BufferWorthClearing(hut)
                || world.CarriersAt(hut.Tile) >= world.CarriersAllowedAt(hut))
            {
                continue;
            }

            int cost = world.TravelCost.TicksBetween(villager.Tile, hut.Tile);
            if (cost != TravelCostField.Unreachable && cost < best)
            {
                best = cost;
                nearest = hut;
            }
        }

        if (nearest is null)
        {
            return false;
        }

        villager.WorkNote = string.Empty;
        villager.ErrandX = nearest.Tile.X;
        villager.ErrandY = nearest.Tile.Y;
        villager.State = VillagerState.ClearingABuffer;
        Travel(world, villager, nearest.Position, VillagerState.ClearingABuffer);
        return true;
    }

    /// <summary>
    /// ⭐⭐ THE ARMFUL IS THE GOOD THAT SENT THE CARRIER (D664, rule A): the one <see cref="SimWorld.GoodWorthClearing"/>
    /// names. A food fills the armful from every food held, as it always did (D362); a hide fills it with hides, and
    /// the meat scraps below an armful stay — a hide goes to a warehouse where meat goes to a granary, one kind of
    /// store per armful (D420).
    /// </summary>
    /// <remarks>
    /// ⛔ Until D664 the pickup took <i>any</i> food first, whatever the amount, and a hide only into an empty armful — so a
    /// carrier the test had sent for 50 hides took 29 meat scraps and left the hides, every time, until the lodge held
    /// exactly no meat (Joe's Year-54 village, two years). D371's lesson, found again: <i>approve the load you will
    /// actually pick up.</i>
    /// </remarks>
    private static void TakeTheArmfulThatSentThem(SimWorld world, Villager villager, Workplace workplace, int room, bool intoStorage)
    {
        // ⭐ The hides (or any non-food good) the test named: a whole armful of them, and nothing else (D664).
        if (world.GoodWorthClearing(workplace) is Goods named && !world.GoodsCatalog.Edible(named))
        {
            int hides = Smallest(room, Fits(named), workplace.Store[named]);
            if (hides > 0 && workplace.Store.TryTake(named, hides))
            {
                villager.Carried.Receive(named, hides);
            }

            return;
        }

        // Otherwise the food, exactly as it always was (D362): every food held, up to the armful — whatever the test
        // says on arrival, as before, so a carrier who set off for food and finds the granary filled meanwhile still
        // carries what they came for (the first draft of D664 sent them home empty, and three harness valleys froze).
        IReadOnlyList<Goods> edible = world.GoodsCatalog.EdibleGoods;
        for (int g = 0; g < edible.Count && room > 0; g++)
        {
            int held = workplace.Store[edible[g]];
            int take = Smallest(held, room, Fits(edible[g]));
            if (take > 0 && workplace.Store.TryTake(edible[g], take))
            {
                villager.Carried.Receive(edible[g], take);
                room -= take;
            }
        }

        // ⭐ EMPTIED INTO STORAGE ONLY AS FAR AS STORAGE HAS ROOM (`food-in-the-huts.md §5a`, D1280, Joe: "Build (A)"). Ravenscar's
        // fishing hut, Year 70: its cart took 240 to the one granary set to take fish, which had room for 20, and the rest went
        // down at the door — 3,647 fish on the ground, under the roof, counted against the limit, the fishers stood down. What
        // does not fit stays in the hut, counted and fetchable. ⚠️ Not the marketer's (`intoStorage` false): their load goes
        // to a counter first (D358), which storage's room does not measure.
        int Fits(Goods goods) => intoStorage ? world.StorageRoomFor(goods) : int.MaxValue;
    }

    /// <summary>
    /// Whether a hut holds more than one armful of the good worth clearing (`food-in-the-huts.md §5`): a cart is taken for a
    /// load, never for an armful — on grass it is slower than the arms (§6).
    /// </summary>
    private static bool MoreThanAnArmfulToClear(SimWorld world, Workplace hut, int armful) =>
        world.GoodWorthClearing(hut) is Goods good
        && (world.GoodsCatalog.Edible(good) ? world.FoodIn(hut.Store) : hut.Store[good]) > armful;

    /// <summary>
    /// ⭐ A FISHER'S OR HUNTER'S FOOD WITH NOWHERE TO GO GOES BACK INTO THEIR OWN HUT, NOT ONTO THE GROUND (`food-in-the-huts.md
    /// §5a`, D1280, Joe: "Build (A)"). The room a load was taken for can be gone by the time it arrives — Ravenscar's tidiers filled
    /// the granary with the heap itself — and the door (D96, D370) was the last resort. A hut is a store: counted, fetchable by a
    /// marketer, and drawn. ⚠️ Food only, and only while the hut has room: a hunter who tidied logs or hides off the ground keeps
    /// the door, and so does a laborer, who has no hut. True when they set off back.
    /// </summary>
    private static bool TookItBackToTheHut(SimWorld world, Villager villager)
    {
        if (!villager.IsCarrying || WorkplaceOf(world, villager) is not { IsAHutCartOwner: true } hut || hut.Store.FreeSpace <= 0)
        {
            return false;
        }

        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            if (villager.Carried[(Goods)g] > 0 && !world.GoodsCatalog.Edible((Goods)g))
            {
                return false;
            }
        }

        ReturnTheHutsCart(world, villager, hut);
        return true;
    }

    /// <summary>
    /// The load back on the hut's shelf (§5a, D1280) — every good, as far as it fits, and what will not set down at the hut's door,
    /// D96's rule. Nothing made, nothing recorded: the goods only move.
    /// </summary>
    private static void PutItBackInTheHut(SimWorld world, Villager villager, Workplace hut)
    {
        for (int g = 0; g < villager.Carried.Slots; g++)
        {
            var goods = (Goods)g;
            int held = villager.Carried[goods];
            if (held > 0)
            {
                villager.Carried.TryTake(goods, hut.Store.Add(goods, held));
            }
        }

        if (villager.IsCarrying)
        {
            SetDownWhereTheyStand(world, villager);
        }
    }

    /// <summary>
    /// ⭐ The hut's cart goes back to the hut (`food-in-the-huts.md §5`, D965): the clearing walk with empty arms, whose arrival
    /// (<see cref="TakeFromTheBuffer"/>) parks it — and loads again if the hut holds more. The cart lives where the next carry begins.
    /// </summary>
    private static void ReturnTheHutsCart(SimWorld world, Villager villager, Workplace hut)
    {
        villager.WorkNote = string.Empty;
        villager.ErrandX = hut.Tile.X;
        villager.ErrandY = hut.Tile.Y;
        villager.ActionTicksRemaining = 0;
        villager.State = VillagerState.ClearingABuffer;
        Travel(world, villager, hut.Position, VillagerState.ClearingABuffer);
    }

    /// <summary>An armful out of the buffer — the good that sent the carrier (D664) — and to a store by the ordinary path.</summary>
    private static void TakeFromTheBuffer(SimWorld world, Villager villager)
    {
        var at = new GridPos(villager.ErrandX, villager.ErrandY);
        villager.ErrandX = 0;
        villager.ErrandY = 0;

        // ⭐ THE HUT'S OWN CART (`food-in-the-huts.md §5`, D965): at their own lodge or fishing hut, a cart they push in is
        // parked at its door first — a round trip worn, a new cart's walk in not (§13.2) — and taken again for a load of more
        // than an armful, as the market's is taken at its door (`TakeTheWorksCart`: one pusher a hut).
        Workplace? own = WorkplaceOf(world, villager);
        bool atOwnHut = own is { IsAHutCartOwner: true } && villager.Tile == own.Tile;

        // ⭐ A load brought back because no store had room goes into the hut first (§5a, D1280); what will not fit goes down here.
        if (atOwnHut && villager.IsCarrying)
        {
            PutItBackInTheHut(world, villager, own!);
        }

        if (atOwnHut && villager.CartForTheWorks && villager.PushingACart)
        {
            ParkTheWorksCart(world, villager, own!);
        }

        Workplace? workplace = atOwnHut ? own : null;
        for (int i = 0; i < world.Workplaces.Count && workplace is null; i++)
        {
            if (world.Workplaces[i].Tile == at && !world.Workplaces[i].IsSite)
            {
                workplace = world.Workplaces[i];
            }
        }

        if (workplace is not null)
        {
            int armful = SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity);
            if (atOwnHut && MoreThanAnArmfulToClear(world, workplace, armful))
            {
                TakeTheWorksCart(world, villager, workplace);
            }

            bool carted = atOwnHut && villager.CartForTheWorks && villager.PushingACart;
            TakeTheArmfulThatSentThem(world, villager, workplace, carted ? armful * world.Config.CartArmfuls : armful, intoStorage: true);
        }

        if (!villager.IsCarrying)
        {
            // Somebody else got there first, or the hut is gone. Not an error.
            GoHome(world, villager);
            return;
        }

        // ⭐ AND THEY STAND ON THE HUT FOR THE TICK THEY LOAD (D373, Joe: *"it looks like they
        // stop a few pixels before actually going to it and then turn around"*). This called
        // `HaulOrSetDown` here — the first step of the haul in the same tick as the arrival —
        // so at no tick the view could draw was the villager's position the hut's; a hunter
        // whose home stood beside the lodge read home → home-with-meat → cart → home, and on
        // screen walked towards the lodge and turned round short of it. The `HaulingToStore`
        // arm of `Decide` takes the haul up next tick, as it does for every other load.
        villager.State = VillagerState.HaulingToStore;
    }

    private static void PickUpFromTheGround(SimWorld world, Villager villager)
    {
        var at = new GridPos(villager.ErrandX, villager.ErrandY);
        villager.ErrandX = 0;
        villager.ErrandY = 0;

        // ⭐ EVERY GOOD IN THE HEAP, IN ID ORDER (D211). This named three, so a heap of stone
        // was a heap nobody could ever tidy away — and since D211 the clearing path can make
        // one. The order is food, logs, firewood as before, and the armful is still one
        // `carry_capacity` between them: the rule that stops tidying being a teleport.
        // ⛔ ONLY WHAT HAS A SHELF (D371). A good on this tile that no reachable storage will take
        // stays on the ground — picking it up put it straight back down at the full door and
        // sent everybody to fetch it again. `HasAShelf` is the question `NearestGroundStack`
        // asked to send us here, asked of each stack in turn.
        //
        // ⛔⛔ AND SHORTEST FIRST, NOT FOOD FIRST (D409). Id order put forage (id 0) in every armful
        // ahead of everything else on the tile, and a cold start's cart is the one store that
        // takes both food and fuel: forage heaped beside a full cart took every slot a fetch freed,
        // the 428 firewood heaped on the same tile never went in, and homes — which fetch from
        // stores, never from heaps — froze beside it. Five shipped seeds of six, measured. So the
        // armful takes first the good the stores hold least of against the player's own number
        // for it; a good with no limit keeps its place after them, in id order, which is what
        // keeps a village with no limits byte-identical.
        int room = SchoolGives.Load(world.Config, villager, world.Config.CarryCapacity);
        List<Goods> order = OrderToPickUp(world, at, villager.Carried.Slots);
        for (int i = 0; i < order.Count && room > 0; i++)
        {
            Goods goods = order[i];
            int took = world.TakeFromGround(at, goods, room);
            villager.Carried.Receive(goods, took);
            room -= took;
        }

        if (!villager.IsCarrying)
        {
            // Somebody got here first. Not an error — reconsider next tick.
            GoHome(world, villager);
            return;
        }

        villager.State = VillagerState.HaulingToStore;
        HaulOrSetDown(world, villager);
    }

    /// <summary>
    /// The goods on a heap's tile that some store would take, <b>shortest against the player's
    /// limit first</b> (D409) — then the unlimited ones, in id order.
    /// </summary>
    /// <remarks>
    /// Short is <em>what the stores hold, as a share of the limit</em>: stores, because that is what
    /// a home can fetch from, and a share, so 0 of 400 firewood outranks 1,500 of 2,000 forage.
    /// Ties fall to id order, so the answer never depends on anything but the state.
    /// </remarks>
    private static List<Goods> OrderToPickUp(SimWorld world, GridPos at, int slots)
    {
        var limited = new List<(long Share, int Id)>();
        var order = new List<Goods>();
        for (int g = 0; g < slots; g++)
        {
            var goods = (Goods)g;
            if (world.GroundStackAt(at, goods) <= 0 || world.NearestStorageWithRoomFor(at, goods) is null)
            {
                continue;
            }

            if (world.StockLimits.For(goods) is int limit)
            {
                long share = limit <= 0 ? long.MaxValue : (long)world.InStores(goods) * 1_000_000 / limit;
                limited.Add((share, g));
            }
            else
            {
                order.Add(goods);
            }
        }

        limited.Sort(static (a, b) => a.Share != b.Share ? a.Share.CompareTo(b.Share) : a.Id.CompareTo(b.Id));
        var first = new List<Goods>(limited.Count + order.Count);
        for (int i = 0; i < limited.Count; i++)
        {
            first.Add((Goods)limited[i].Id);
        }

        first.AddRange(order);
        return first;
    }
}
